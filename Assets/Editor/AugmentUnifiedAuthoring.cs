#if UNITY_EDITOR
using System.IO;
using ChaosDice;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class AugmentUnifiedAuthoring
{
    private const string Root="Assets/Resources/VFX/AugmentUnified/";
    private static T Scene<T>() where T:Component
    {foreach(var obj in Resources.FindObjectsOfTypeAll<T>())if(obj.gameObject.scene.IsValid())return obj;return null;}
    private static Transform Named(string name)
    {foreach(var obj in Resources.FindObjectsOfTypeAll<Transform>())if(obj.gameObject.scene.IsValid()&&obj.name==name)return obj;return null;}
    private static void Ref(Object target,string name,Object value)
    {Undo.RecordObject(target,"Wire unified augment presentation");var so=new SerializedObject(target);so.FindProperty(name).objectReferenceValue=value;so.ApplyModifiedProperties();}
    private static GameObject Child(Transform parent,string name,params System.Type[] components)
    {var found=parent.Find(name);if(found!=null)return found.gameObject;var go=new GameObject(name,components);Undo.RegisterCreatedObjectUndo(go,"Add unified augment presentation");go.transform.SetParent(parent,false);return go;}
    private static TMP_Text Label(Transform parent,string name,TMP_FontAsset font,Vector2 pos,Vector2 size,float fontSize)
    {
        var found=parent.Find(name);if(found!=null)return found.GetComponent<TMP_Text>();
        var go=Child(parent,name,typeof(RectTransform),typeof(TextMeshProUGUI));var label=go.GetComponent<TextMeshProUGUI>();
        label.font=font;label.fontSize=fontSize;label.color=new Color32(24,24,24,255);label.raycastTarget=false;
        label.alignment=TextAlignmentOptions.TopLeft;label.text="";label.rectTransform.anchoredPosition=pos;label.rectTransform.sizeDelta=size;
        return label;
    }
    private static Image Icon(Transform parent,string name,string key,Vector2 pos,Vector2 size)
    {
        var found=parent.Find(name);if(found!=null)return found.GetComponent<Image>();
        var go=Child(parent,name,typeof(RectTransform),typeof(Image));var im=go.GetComponent<Image>();
        im.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+key+".png");im.preserveAspect=true;im.raycastTarget=false;
        im.rectTransform.anchoredPosition=pos;im.rectTransform.sizeDelta=size;return im;
    }
    [MenuItem("Tools/ChaosDice/Apply Unified Augment Presentation")]
    public static void Apply()
    {
        if(Application.isPlaying)throw new System.InvalidOperationException("Author in Edit Mode only.");
        foreach(var file in Directory.GetFiles(Root,"*.png"))
        {
            var path=file.Replace('\\','/');var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.filterMode=FilterMode.Bilinear;
            if(Path.GetFileNameWithoutExtension(path)=="receipt_paper_master")
            {var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(0,1);importer.SetTextureSettings(settings);importer.spriteBorder=new Vector4(24,28,24,82);}
            importer.SaveAndReimport();
        }
        var art=AssetDatabase.LoadAssetAtPath<AugmentCombatArt>("Assets/Resources/Combat/AugmentCombatArt.asset");
        foreach(var pair in new[]{new[]{"execution","vfx_execution_cross"},new[]{"carry","vfx_pierce_narrow"},new[]{"thorns","vfx_thorn_field"},new[]{"thornHit","vfx_thorn_shards"},new[]{"core","vfx_core_ember"},new[]{"shield","icon_base_shield"},new[]{"impact","vfx_base_roar_wave"}})
            Ref(art,pair[0],AssetDatabase.LoadAssetAtPath<Sprite>(Root+pair[1]+".png"));
        var view=Scene<GambleSettlementView>();if(view==null)throw new System.InvalidOperationException("Saved settlement view is required.");
        Undo.RecordObject(view.Art.GetComponent<Image>(),"Assign extensible receipt paper");
        view.Art.GetComponent<Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"receipt_paper_master.png");view.Art.GetComponent<Image>().type=Image.Type.Sliced;
        view.Art.GetComponent<Image>().pixelsPerUnitMultiplier=1143f/view.Art.rect.width;
        var component=view.GetComponent<GambleReceiptFactors>()??Undo.AddComponent<GambleReceiptFactors>(view.gameObject);
        var scrollObject=Child(view.Art,"FactorScroll",typeof(RectTransform),typeof(ScrollRect));var rect=(RectTransform)scrollObject.transform;
        rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-18);rect.sizeDelta=new Vector2(-56,0);
        var viewport=Child(rect,"Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D));var vp=(RectTransform)viewport.transform;
        vp.anchorMin=Vector2.zero;vp.anchorMax=Vector2.one;vp.offsetMin=vp.offsetMax=Vector2.zero;viewport.GetComponent<Image>().color=Color.clear;
        var existingContent=vp.Find("IncomeContent") as RectTransform;
        var text=existingContent!=null?existingContent.Find("AppliedFactors").GetComponent<TMP_Text>():Label(vp,"AppliedFactors",view.Amount.font,Vector2.zero,new Vector2(304,0),28);
        text.rectTransform.anchorMin=new Vector2(0,1);text.rectTransform.anchorMax=Vector2.one;text.rectTransform.pivot=new Vector2(.5f,1);text.rectTransform.sizeDelta=Vector2.zero;
        var scroll=scrollObject.GetComponent<ScrollRect>();scroll.viewport=vp;scroll.content=existingContent!=null?existingContent:text.rectTransform;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
        var interaction=scrollObject.GetComponent<GambleReceiptInteraction>()??Undo.AddComponent<GambleReceiptInteraction>(scrollObject);Ref(interaction,"owner",component);
        Ref(component,"view",view);Ref(component,"factors",text);Ref(component,"list",scroll);Ref(component,"inputArea",Named("Buttons"));Ref(view,"receiptFactors",component);
        if(existingContent!=null)GambleIncomeRowsAuthoring.Align();
        var rules=Scene<RuleDraftSystem>();
        var hp=Named("BaseHpGauge");var hudRoot=Child(hp,"UnifiedAugmentStates",typeof(RectTransform));
        var hud=hudRoot.GetComponent<AugmentUnifiedHud>()??Undo.AddComponent<AugmentUnifiedHud>(hudRoot);
        Ref(hud,"rules",rules);Ref(hud,"shield",Icon(hudRoot.transform,"Shield","icon_base_shield",new Vector2(-340,40),new Vector2(32,32)));
        Ref(hud,"core",Icon(hudRoot.transform,"Core","vfx_core_ember",new Vector2(-298,40),new Vector2(28,36)));
        Ref(hud,"cliff",Label(hudRoot.transform,"CliffState",view.Amount.font,new Vector2(0,42),new Vector2(220,32),24));
        var augment=Named("AugmentContent");
        for(var i=0;i<4;i++)
        {
            var slot=augment.Find("AugmentSlot"+i);if(slot==null)continue;var descRoot=slot.Find("Description") as RectTransform;var desc=descRoot.GetComponentInChildren<TMP_Text>(true);
            if(slot.Find("CurrentState")==null)
            {Undo.RecordObject(descRoot,"Separate owned description and current state");descRoot.anchoredPosition+=new Vector2(0,18);
                Label(slot,"CurrentState",desc.font,new Vector2(descRoot.anchoredPosition.x,-86),new Vector2(descRoot.rect.width,36),22);}
        }
        var couponRoot=Child(augment,"CouponState",typeof(RectTransform));((RectTransform)couponRoot.transform).anchoredPosition=new Vector2(0,-575);
        var coupon=couponRoot.GetComponent<AugmentCouponView>()??Undo.AddComponent<AugmentCouponView>(couponRoot);
        Ref(coupon,"rules",rules);Ref(coupon,"status",Label(couponRoot.transform,"Status",view.Amount.font,new Vector2(20,0),new Vector2(740,34),22));
        Ref(coupon,"couponIcon",Icon(couponRoot.transform,"Coupon","icon_discount_coupon",new Vector2(-400,0),new Vector2(44,24)));
        EditorUtility.SetDirty(art);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("Unified augment references authored. Review and save the scene explicitly.");
    }
}
#endif
