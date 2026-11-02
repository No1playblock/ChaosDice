using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    /// <summary>Deforms only the rendered cat mesh. Animator, raycasts and muzzle transforms are untouched.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerUpgradePictureEffect : BaseMeshEffect
    {
        private Vector2 factor = Vector2.one;

        internal void SetFactor(Vector2 value)
        {
            if (factor == value) return;
            factor = value;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        /// <inheritdoc />
        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || factor == Vector2.one || vertices.currentVertCount == 0) return;
            var vertex = default(UIVertex);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                min = Vector2.Min(min, vertex.position);
                max = Vector2.Max(max, vertex.position);
            }
            var foot = new Vector3((min.x + max.x) * 0.5f, min.y, 0f);
            for (var i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                var offset = vertex.position - foot;
                vertex.position = foot + new Vector3(offset.x * factor.x, offset.y * factor.y, offset.z);
                vertices.SetUIVertex(vertex, i);
            }
        }

        protected override void OnDisable()
        {
            factor = Vector2.one;
            base.OnDisable();
        }
    }
}
