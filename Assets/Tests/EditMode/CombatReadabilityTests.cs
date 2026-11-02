using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChaosDice.Tests
{
    public sealed class CombatReadabilityTests
    {
        private GameObject owner;
        private ObjectPoolManager pool;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [SetUp] public void SetUp()
        {
            owner = new GameObject("ReadabilityFixture", typeof(RectTransform));
            pool = owner.AddComponent<ObjectPoolManager>();
            typeof(ObjectPoolManager).GetField("activeUiRoot", Private).SetValue(pool, owner.transform);
        }
        [TearDown] public void TearDown() { Object.DestroyImmediate(owner); }
        private object Call(string method, params object[] args) { return typeof(ObjectPoolManager).GetMethod(method, Private).Invoke(pool,args); }
        private void Queue(float delay=0f)
        {
            Call("QueueReadableEffect",CombatReadabilityGraphic.Glyph.Splash,Vector2.zero,Vector2.one,80f,Color.white,.2f,delay,0);
        }
        [Test] public void EveryGlyphUsesPaintedSprite_AndFieldAndSplashCentersStayTransparent()
        {
            var go=new GameObject("PaintedArt",typeof(RectTransform),typeof(CombatReadabilityGraphic));
            go.transform.SetParent(owner.transform,false);
            var image=go.GetComponent<CombatReadabilityGraphic>();
            foreach(CombatReadabilityGraphic.Glyph kind in System.Enum.GetValues(typeof(CombatReadabilityGraphic.Glyph)))
            {
                image.SetGlyph(kind);
                Assert.That(image.sprite,Is.Not.Null,kind.ToString());
                Assert.That(image.mainTexture,Is.SameAs(image.sprite.texture));
                Assert.That(image.color,Is.EqualTo(Color.white));
                Assert.That(image.preserveAspect,Is.True);
                Assert.That(image.raycastTarget,Is.False);
                var path=UnityEditor.AssetDatabase.GetAssetPath(image.sprite);
                StringAssert.StartsWith("Assets/Resources/VFX/LegacyReplacement/",path);
                var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
                Assert.That(importer.mipmapEnabled,Is.False);
                Assert.That(importer.textureCompression,Is.EqualTo(UnityEditor.TextureImporterCompression.Uncompressed));
                if(kind!=CombatReadabilityGraphic.Glyph.Field && kind!=CombatReadabilityGraphic.Glyph.Splash) continue;
                var source=new Texture2D(2,2);
                try {
                    Assert.That(ImageConversion.LoadImage(source,System.IO.File.ReadAllBytes(path)),Is.True);
                    var pixels=source.GetPixels32();
                    for(var y=source.height*4/10;y<source.height*6/10;y++)
                        for(var x=source.width*4/10;x<source.width*6/10;x++)
                            Assert.That(pixels[y*source.width+x].a,Is.Zero,kind+" has opaque center");
                } finally { Object.DestroyImmediate(source); }
            }
        }
        [Test] public void FieldPaddingCompensation_AndCurseResolveNewPngWithoutTint()
        {
            var item=Call("AcquireFieldVfx");
            typeof(ObjectPoolManager).GetMethod("SetFieldImage",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{item,440f,.65f});
            var type=item.GetType();
            var rect=(RectTransform)type.GetField("RectTransform").GetValue(item);
            Assert.That(rect.sizeDelta.x,Is.EqualTo(440f*512f/410f).Within(.01f));
            var graphic=(CombatReadabilityGraphic)type.GetField("Outline").GetValue(item);
            Assert.That(graphic.sprite.name,Is.EqualTo("vfx_field_v2"));
            Assert.That(graphic.color,Is.EqualTo(new Color(1,1,1,.65f)));
            var curse=(Sprite)Call("LoadCurseMarkSprite");
            Assert.That(curse.name,Is.EqualTo("vfx_curse_mark_v2"));
            Assert.That((Color)typeof(ObjectPoolManager).GetField("CurseMarkColor",BindingFlags.Static|BindingFlags.NonPublic)
                .GetValue(null),Is.EqualTo(Color.white));
        }
        [Test] public void DelayedEffect_DoesNotAppearEarly_AndReturnsToPool()
        {
            Queue(.1f);
            var glyph=owner.GetComponentInChildren<CombatReadabilityGraphic>(true);
            Assert.That(glyph.gameObject.activeSelf,Is.False);
            Call("UpdateReadableEffects",.11f); Assert.That(glyph.gameObject.activeSelf,Is.True);
            Call("UpdateReadableEffects",.3f); Assert.That(glyph.gameObject.activeSelf,Is.False);
            Queue(); Assert.That(owner.GetComponentsInChildren<CombatReadabilityGraphic>(true).Length,Is.EqualTo(1));
        }
        [Test] public void SaturationIsBounded_AndClearCancelsDelayedEffects()
        {
            for(var i=0;i<40;i++) Queue(1f);
            Assert.That(owner.GetComponentsInChildren<CombatReadabilityGraphic>(true).Length,Is.EqualTo(32));
            Call("ClearReadableEffects"); Call("UpdateReadableEffects",2f);
            foreach(var g in owner.GetComponentsInChildren<CombatReadabilityGraphic>(true)) Assert.That(g.gameObject.activeSelf,Is.False);
        }
        [Test] public void StatusCrowding_PrioritizesStops_AndShowsAtMostThree()
        {
            var visual=owner.AddComponent<EnemyStatusVisual>();
            visual.Render(StatusKind.Slow|StatusKind.Stop|StatusKind.Dot|StatusKind.Displace,true,true);
            Assert.That(owner.transform.Find("EnemyStatusLayer/FrozenDiamond").gameObject.activeSelf,Is.True);
            Assert.That(owner.transform.Find("EnemyStatusLayer/StunOrbit").gameObject.activeSelf,Is.True);
            Assert.That(owner.transform.Find("EnemyStatusLayer/SlowRing").gameObject.activeSelf,Is.True);
            Assert.That(owner.transform.Find("EnemyStatusLayer/DotSquare").gameObject.activeSelf,Is.False);
            visual.Render(StatusKind.Dot,false);
            Assert.That(owner.transform.Find("EnemyStatusLayer/DotSquare").gameObject.activeSelf,Is.True);
            Assert.That(owner.transform.Find("EnemyStatusLayer/SlowRing").gameObject.activeSelf,Is.False);
            visual.Render(StatusKind.None,false);
            Assert.That(owner.transform.Find("EnemyStatusLayer/DotSquare").gameObject.activeSelf,Is.False);
        }
    }
}
