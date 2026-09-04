using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class MonoScriptIntegrityTests
    {
        [Test]
        public void CoreMonoBehaviours_HaveExactlyOneMonoScript()
        {
            var monoBehaviourTypes = typeof(GameLoopManager).Assembly
                .GetTypes()
                .Where(type => typeof(MonoBehaviour).IsAssignableFrom(type) && type != typeof(MonoBehaviour))
                .OrderBy(type => type.FullName)
                .ToArray();

            Assert.That(monoBehaviourTypes, Is.Not.Empty, "ChaosDice.Core MonoBehaviour 타입을 찾지 못했습니다.");

            foreach (var type in monoBehaviourTypes)
            {
                var scripts = AssetDatabase.FindAssets($"t:MonoScript {type.Name}")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<MonoScript>)
                    .Where(script => script != null && script.GetClass() == type)
                    .ToArray();

                Assert.That(
                    scripts.Length,
                    Is.EqualTo(1),
                    $"{type.FullName}: MonoScript가 정확히 1개여야 합니다. 클래스명 = 파일명 규칙 위반");
            }
        }
    }
}
