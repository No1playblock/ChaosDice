using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ChaosDice.Tests
{
    public sealed class EnemyWhiteSilhouetteRenderTests
    {
        [Test] public void ProductionShader_DiscardsTextureRgb_PreservesAlphaShape_AtNinetyPercent()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("SilhouettePixelFixture",typeof(RectTransform),typeof(Canvas));
            SceneManager.MoveGameObjectToScene(root,scene);
            var cameraObject=new GameObject("PixelCamera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraObject,scene);
            var camera=cameraObject.GetComponent<Camera>();camera.scene=scene;camera.orthographic=true;camera.orthographicSize=32;
            camera.transform.position=new Vector3(0,0,-100);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var target=new RenderTexture(64,64,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var readback=new Texture2D(64,64,TextureFormat.RGBA32,false,true);
            var texture=new Texture2D(4,1,TextureFormat.RGBA32,false,true);texture.filterMode=FilterMode.Point;
            texture.SetPixels(new[]{Color.red,Color.blue,new Color(0,1,0,.5f),Color.clear});texture.Apply();
            var sprite=Sprite.Create(texture,new Rect(0,0,4,1),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            var previous=RenderTexture.active;
            try
            {
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                ((RectTransform)root.transform).sizeDelta=new Vector2(64,64);
                var go=new GameObject("RealShaderImage",typeof(RectTransform),typeof(Image));go.transform.SetParent(root.transform,false);
                var image=go.GetComponent<Image>();image.sprite=sprite;image.color=new Color(.1f,.2f,.3f,1);
                image.rectTransform.sizeDelta=new Vector2(64,64);var normal=image.material;
                var effect=go.AddComponent<EnemyHitSilhouette>();effect.SetFlashing(true);
                camera.targetTexture=target;Canvas.ForceUpdateCanvases();image.Rebuild(CanvasUpdate.PreRender);camera.Render();
                RenderTexture.active=target;readback.ReadPixels(new Rect(0,0,64,64),0,0);readback.Apply();
                var red=readback.GetPixel(8,32);var blue=readback.GetPixel(24,32);var half=readback.GetPixel(40,32);var hole=readback.GetPixel(56,32);
                Assert.That(red.r,Is.EqualTo(red.g).Within(.01f));Assert.That(red.g,Is.EqualTo(red.b).Within(.01f));
                Assert.That(blue.r,Is.EqualTo(red.r).Within(.01f),"different source RGB becomes the same silhouette");
                Assert.That(red.r,Is.EqualTo((250f/255f)*.9f).Within(.015f));
                Assert.That(half.r,Is.EqualTo(red.r*.5f).Within(.015f));Assert.That(hole.r,Is.LessThan(.01f));
                var dir=Path.GetFullPath("Temp/EnemyWhiteSilhouette-20261101");Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir,"shader-pixel-proof.png"),readback.EncodeToPNG());
                effect.Restore();Assert.That(image.material,Is.SameAs(normal));
                TestContext.WriteLine("opaque="+red+" blue-source="+blue+" half-alpha="+half+" transparent="+hole);
            }
            finally
            {
                RenderTexture.active=previous;camera.targetTexture=null;
                Object.DestroyImmediate(readback);Object.DestroyImmediate(target);Object.DestroyImmediate(sprite);Object.DestroyImmediate(texture);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
