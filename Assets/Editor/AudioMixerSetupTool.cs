using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace ChaosDice.EditorTools
{
    public static class AudioMixerSetupTool
    {
        private const string MixerPath = "Assets/Audio/ChaosDiceMixer.mixer";
        private const string SettingsPath = "Assets/Audio/Settings/AudioSystemSettings.asset";
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [MenuItem("Chaos Dice/Audio/Create And Wire Mixer")]
        public static void CreateAndWireMixer()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null)
            {
                throw new InvalidOperationException($"Mixer already exists at {MixerPath}; refusing to overwrite it.");
            }

            var controllerType = RequireType("UnityEditor.Audio.AudioMixerController");
            var groupType = RequireType("UnityEditor.Audio.AudioMixerGroupController");
            var snapshotType = RequireType("UnityEditor.Audio.AudioMixerSnapshotController");
            var parameterPathType = RequireType("UnityEditor.Audio.AudioParameterPath");
            var groupParameterPathType = RequireType("UnityEditor.Audio.AudioGroupParameterPath");

            var createController = RequireMethod(controllerType, "CreateMixerControllerAtPath", StaticFlags, typeof(string));
            var controller = createController.Invoke(null, new object[] { MixerPath });
            var master = RequireProperty(controllerType, "masterGroup").GetValue(controller);

            var createGroup = RequireMethod(controllerType, "CreateNewGroup", InstanceFlags, typeof(string), typeof(bool));
            var addChild = RequireMethod(controllerType, "AddChildToParent", InstanceFlags, groupType, groupType);
            var bgm = createGroup.Invoke(controller, new object[] { "BGM", true });
            var sfx = createGroup.Invoke(controller, new object[] { "SFX", true });
            var bgmDuck = createGroup.Invoke(controller, new object[] { "BGMDuck", true });
            addChild.Invoke(controller, new[] { bgm, master });
            addChild.Invoke(controller, new[] { sfx, master });
            addChild.Invoke(controller, new[] { bgmDuck, bgm });

            var snapshotsProperty = RequireProperty(controllerType, "snapshots");
            var targetSnapshotProperty = RequireProperty(controllerType, "TargetSnapshot");
            var startSnapshotProperty = RequireProperty(controllerType, "startSnapshot");
            var snapshots = (Array)snapshotsProperty.GetValue(controller);
            if (snapshots == null || snapshots.Length != 1)
            {
                throw new InvalidOperationException("A new mixer did not contain exactly one default snapshot.");
            }

            var normalSnapshot = snapshots.GetValue(0);
            ((UnityEngine.Object)normalSnapshot).name = "SnapshotNormal";
            targetSnapshotProperty.SetValue(controller, normalSnapshot);
            RequireMethod(controllerType, "CloneNewSnapshotFromTarget", InstanceFlags, typeof(bool))
                .Invoke(controller, new object[] { false });
            var duckedSnapshot = targetSnapshotProperty.GetValue(controller);
            ((UnityEngine.Object)duckedSnapshot).name = "SnapshotDucked";
            startSnapshotProperty.SetValue(controller, normalSnapshot);

            var setVolume = RequireMethod(groupType, "SetValueForVolume", InstanceFlags, controllerType, snapshotType, typeof(float));
            setVolume.Invoke(bgmDuck, new[] { controller, normalSnapshot, (object)0f });
            setVolume.Invoke(bgmDuck, new[] { controller, duckedSnapshot, (object)(-10f) });

            var getVolumeGuid = RequireMethod(groupType, "GetGUIDForVolume", InstanceFlags);
            var bgmVolumeGuid = getVolumeGuid.Invoke(bgm, null);
            var sfxVolumeGuid = getVolumeGuid.Invoke(sfx, null);
            var addExposedParameter = RequireMethod(controllerType, "AddExposedParameter", InstanceFlags, parameterPathType);
            var groupPathConstructor = groupParameterPathType.GetConstructor(InstanceFlags, null, new[] { groupType, typeof(GUID) }, null) ??
                throw new MissingMethodException(groupParameterPathType.FullName, ".ctor");
            AddExposedParameter(controller, groupPathConstructor, addExposedParameter, bgm, bgmVolumeGuid);
            AddExposedParameter(controller, groupPathConstructor, addExposedParameter, sfx, sfxVolumeGuid);
            RenameExposedParameters(controller, controllerType, bgmVolumeGuid, sfxVolumeGuid);

            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var settings = AssetDatabase.LoadAssetAtPath<AudioSystemSettings>(SettingsPath);
            if (mixer == null || settings == null)
            {
                throw new InvalidOperationException("Mixer or AudioSystemSettings could not be loaded after creation.");
            }

            settings.Mixer = mixer;
            settings.BgmOutput = FindSingleGroup(mixer, "BGMDuck");
            settings.SfxOutput = FindSingleGroup(mixer, "SFX");
            settings.SnapshotNormal = mixer.FindSnapshot("SnapshotNormal");
            settings.SnapshotDucked = mixer.FindSnapshot("SnapshotDucked");
            settings.RuleTel = null;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            VerifyMixer(controllerType, groupType, snapshotType, controller, bgmDuck);
            Debug.Log("[AudioMixerSetupTool] Created mixer, wired settings, and verified E3/E4.");
        }

        private static void AddExposedParameter(
            object controller,
            ConstructorInfo pathConstructor,
            MethodInfo addMethod,
            object group,
            object guid)
        {
            var path = pathConstructor.Invoke(new[] { group, guid });
            addMethod.Invoke(controller, new[] { path });
        }

        private static void RenameExposedParameters(object controller, Type controllerType, object bgmGuid, object sfxGuid)
        {
            var exposedProperty = RequireProperty(controllerType, "exposedParameters");
            var parameters = (Array)exposedProperty.GetValue(controller);
            if (parameters == null || parameters.Length != 2)
            {
                throw new InvalidOperationException($"Expected exactly 2 exposed parameters, found {parameters?.Length ?? 0}.");
            }

            var elementType = parameters.GetType().GetElementType();
            var guidField = elementType.GetField("guid", InstanceFlags);
            var nameField = elementType.GetField("name", InstanceFlags);
            for (var i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters.GetValue(i);
                var guid = guidField.GetValue(parameter);
                if (guid.Equals(bgmGuid))
                {
                    nameField.SetValue(parameter, "BGMVolume");
                }
                else if (guid.Equals(sfxGuid))
                {
                    nameField.SetValue(parameter, "SFXVolume");
                }
                else
                {
                    throw new InvalidOperationException("An unexpected exposed mixer parameter was created.");
                }
                parameters.SetValue(parameter, i);
            }

            exposedProperty.SetValue(controller, parameters);
            RequireMethod(controllerType, "OnChangedExposedParameter", InstanceFlags).Invoke(controller, null);
        }

        private static AudioMixerGroup FindSingleGroup(AudioMixer mixer, string name)
        {
            var groups = mixer.FindMatchingGroups(name).Where(group => group.name == name).ToArray();
            if (groups.Length != 1)
            {
                throw new InvalidOperationException($"Expected one mixer group named {name}, found {groups.Length}.");
            }
            return groups[0];
        }

        private static void VerifyMixer(Type controllerType, Type groupType, Type snapshotType, object controller, object bgmDuck)
        {
            var exposed = (Array)RequireProperty(controllerType, "exposedParameters").GetValue(controller);
            var nameField = exposed.GetType().GetElementType().GetField("name", InstanceFlags);
            var names = exposed.Cast<object>().Select(item => (string)nameField.GetValue(item)).OrderBy(name => name).ToArray();
            if (names.Length != 2 || names[0] != "BGMVolume" || names[1] != "SFXVolume")
            {
                throw new InvalidOperationException("Exposed parameters did not match BGMVolume and SFXVolume exactly.");
            }

            var startSnapshot = RequireProperty(controllerType, "startSnapshot").GetValue(controller) as UnityEngine.Object;
            if (startSnapshot == null || startSnapshot.name != "SnapshotNormal")
            {
                throw new InvalidOperationException("SnapshotNormal is not the start snapshot.");
            }

            var snapshots = (Array)RequireProperty(controllerType, "snapshots").GetValue(controller);
            var normal = snapshots.Cast<object>().Single(item => ((UnityEngine.Object)item).name == "SnapshotNormal");
            var ducked = snapshots.Cast<object>().Single(item => ((UnityEngine.Object)item).name == "SnapshotDucked");
            var getVolume = RequireMethod(groupType, "GetValueForVolume", InstanceFlags, controllerType, snapshotType);
            var normalDb = (float)getVolume.Invoke(bgmDuck, new[] { controller, normal });
            var duckedDb = (float)getVolume.Invoke(bgmDuck, new[] { controller, ducked });
            if (!Mathf.Approximately(normalDb, 0f) || !Mathf.Approximately(duckedDb, -10f))
            {
                throw new InvalidOperationException($"BGMDuck snapshot values were {normalDb} dB and {duckedDb} dB.");
            }

            Debug.Log($"[AudioMixerSetupTool] Verified exposed=[{string.Join(", ", names)}], start={startSnapshot.name}, BGMDuck=({normalDb}, {duckedDb}) dB.");
        }

        private static Type RequireType(string fullName)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName, false))
                .FirstOrDefault(candidate => candidate != null);
            return type ?? throw new InvalidOperationException($"Unity editor type not found: {fullName}");
        }

        private static PropertyInfo RequireProperty(Type type, string name)
        {
            return type.GetProperty(name, InstanceFlags) ??
                throw new MissingMemberException(type.FullName, name);
        }

        private static MethodInfo RequireMethod(Type type, string name, BindingFlags flags, params Type[] parameterTypes)
        {
            return type.GetMethod(name, flags, null, parameterTypes, null) ??
                throw new MissingMethodException(type.FullName, name);
        }
    }
}
