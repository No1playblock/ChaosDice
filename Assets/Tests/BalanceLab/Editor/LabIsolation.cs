using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ChaosDice.BalanceLab
{
    // Synchronous EditMode scope: no frame can run while listeners are detached.
    // Restore the exact delegates (including the user's subscribers), never reset globally.
    internal sealed class LabIsolation : IDisposable
    {
        private readonly Dictionary<FieldInfo, object> events = new Dictionary<FieldInfo, object>();
        private readonly Dictionary<FieldInfo, object> layout = new Dictionary<FieldInfo, object>();
        private readonly UnityEngine.Random.State random;
        private readonly FieldInfo cache;
        private readonly object previousCache;
        public LabIsolation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Balance Lab requires idle EditMode.");
            random = UnityEngine.Random.state;
            foreach (var type in typeof(WaveSystem).Assembly.GetTypes())
            foreach (var ev in type.GetEvents(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var field = type.GetField(ev.Name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (field == null || field.IsInitOnly || !typeof(Delegate).IsAssignableFrom(field.FieldType))
                    throw new InvalidOperationException("Cannot isolate event " + type.FullName + "." + ev.Name);
                events[field] = field.GetValue(null);
            }
            foreach (var field in typeof(SlotLayout).GetFields(BindingFlags.Static | BindingFlags.NonPublic))
                if (!field.IsLiteral) layout[field] = field.GetValue(null) is Array a ? a.Clone() : field.GetValue(null);
            cache = typeof(WaveProgressionBalance).GetField("cached", BindingFlags.Static | BindingFlags.NonPublic);
            previousCache = cache.GetValue(null);
            foreach (var field in events.Keys) field.SetValue(null, null);
            cache.SetValue(null, null);
        }
        public void Dispose()
        {
            foreach (var pair in layout)
            {
                if (pair.Value is Array a) Array.Copy(a, (Array)pair.Key.GetValue(null), a.Length);
                else pair.Key.SetValue(null, pair.Value);
            }
            cache.SetValue(null, previousCache);
            UnityEngine.Random.state = random;
            foreach (var pair in events) pair.Key.SetValue(null, pair.Value);
        }
    }
}
