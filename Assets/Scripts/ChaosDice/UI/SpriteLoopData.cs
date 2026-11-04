using UnityEngine;

namespace ChaosDice
{
    [CreateAssetMenu(menuName = "ChaosDice/Display/Sprite Loop")]
    public sealed class SpriteLoopData : ScriptableObject
    {
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField] private float[] durations = new float[0];

        public int FrameCount => frames.Length;
        public Sprite Frame(int index) => frames[index];
        public float FrameDuration(int index) => durations[index];
        public float Duration
        {
            get
            {
                var total = 0f;
                for (var i = 0; i < durations.Length; i++) total += durations[i];
                return total;
            }
        }

        public bool IsValid
        {
            get
            {
                if (frames.Length == 0 || frames.Length != durations.Length) return false;
                for (var i = 0; i < frames.Length; i++)
                    if (frames[i] == null || durations[i] <= 0f) return false;
                return true;
            }
        }

        public int FrameAt(float elapsed)
        {
            var time = Mathf.Repeat(elapsed, Duration);
            for (var i = 0; i < durations.Length - 1; i++)
            {
                if (time < durations[i]) return i;
                time -= durations[i];
            }
            return frames.Length - 1;
        }
    }
}
