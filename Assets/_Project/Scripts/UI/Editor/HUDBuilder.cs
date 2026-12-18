using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴 Tools > 둘기 > HUD 만들기 : 지금 열린 씬에 HUD를 만들고 Prefabs/UI/HUD.prefab으로 저장한다.
/// 이미지 Import 설정(Sprite, Point, 압축 없음)도 자동으로 맞춘다.
/// </summary>
public static class HUDBuilder
{
    private const string HudArt = "Assets/_Project/Art/UI/HUD/";
    private const string SkillArt = "Assets/_Project/Art/UI/Skills/";
    private const string FontPath = "Assets/_Project/Art/UI/Fonts/CookieRun Black SDF.asset";
    private const string PrefabFolder = "Assets/_Project/Prefabs/UI";
    private const string PrefabPath = PrefabFolder + "/HUD.prefab";

    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);

    [MenuItem("Tools/둘기/HUD 만들기")]
    public static void Build()
    {
        Sprite hpFrame = LoadSprite(HudArt + "UI_Bar_PlayerHp_Frame.png");
        Sprite hpTrack = LoadSprite(HudArt + "UI_Bar_PlayerHp_Track.png");
        Sprite hpFillSprite = LoadSprite(HudArt + "UI_Bar_PlayerHp_Fill.png");
        Sprite pigeonCounter = LoadSprite(HudArt + "UI_Counter_PigeonCount.png");
        Sprite humanCounter = LoadSprite(HudArt + "UI_Counter_HumanCount.png");
        Sprite eyeSlot = LoadSprite(SkillArt + "UI_Slot_EyeAttack.png");
        Sprite eyeCooldown = LoadSprite(SkillArt + "UI_Slot_EyeAttack_Cooldown.png");
        Sprite poopSlot = LoadSprite(SkillArt + "UI_Slot_PoopAttack.png");
        Sprite poopCooldown = LoadSprite(SkillArt + "UI_Slot_PoopAttack_Cooldown.png");

        if (hpFrame == null || hpTrack == null || hpFillSprite == null || pigeonCounter == null || humanCounter == null
            || eyeSlot == null || eyeCooldown == null || poopSlot == null || poopCooldown == null)
        {
            EditorUtility.DisplayDialog("HUD 만들기", "HUD 이미지 일부를 찾지 못했습니다. Console을 확인하세요.", "확인");
            return;
        }

        HUDController existing = Object.FindFirstObjectByType<HUDController>();
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("HUD 만들기", "이 씬에 HUD가 이미 있습니다. 지우고 새로 만들까요?", "새로 만들기", "취소"))
            {
                return;
            }

            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogWarning($"HUD 만들기: 폰트를 찾지 못해 기본 TMP 폰트를 씁니다. ({FontPath})");
        }

        // Canvas
        GameObject root = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        HUDController hud = root.AddComponent<HUDController>();
        root.AddComponent<HUDDebugInput>();

        // 왼쪽 위: 체력바 + 인원 카운터
        RectTransform left = CreateRect("TopLeft", root.transform, TopLeft, new Vector2(40f, -30f), new Vector2(450f, 170f));

        RectTransform hpBar = CreateRect("HpBar", left, TopLeft, Vector2.zero, new Vector2(448f, 72f));
        CreateImage("Track", hpBar, hpTrack, TopLeft, new Vector2(40f, -24f), new Vector2(400f, 32f));
        Image hpFill = CreateImage("Fill", hpBar, hpFillSprite, TopLeft, new Vector2(40f, -24f), new Vector2(400f, 32f));
        hpFill.type = Image.Type.Filled;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        hpFill.fillAmount = 1f;
        CreateImage("Frame", hpBar, hpFrame, TopLeft, Vector2.zero, new Vector2(448f, 72f));

        Image pigeonPanel = CreateImage("MinionCounter", left, pigeonCounter, TopLeft, new Vector2(0f, -88f), new Vector2(184f, 80f));
        TMP_Text minionText = CreateText("Count", pigeonPanel.rectTransform, font, 48f, TopLeft,
            new Vector2(76f, -12f), new Vector2(88f, 56f));

        Image humanPanel = CreateImage("BribedHumanCounter", left, humanCounter, TopLeft, new Vector2(200f, -88f), new Vector2(184f, 80f));
        TMP_Text humanText = CreateText("Count", humanPanel.rectTransform, font, 48f, TopLeft,
            new Vector2(76f, -12f), new Vector2(88f, 56f));

        // 오른쪽 위: 스킬 슬롯 (응가 폭격, 눈빛 공격)
        RectTransform right = CreateRect("TopRight", root.transform, TopRight, new Vector2(-40f, -30f), new Vector2(320f, 152f));
        SkillSlotUI poop = CreateSkillSlot("PoopBombSlot", right, poopSlot, poopCooldown, font, new Vector2(-168f, 0f), new Vector2(152f, 152f));
        SkillSlotUI eye = CreateSkillSlot("EyeAttackSlot", right, eyeSlot, eyeCooldown, font, Vector2.zero, new Vector2(152f, 152f));

        // HUDController 연결
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("hpFill").objectReferenceValue = hpFill;
        so.FindProperty("minionCountText").objectReferenceValue = minionText;
        so.FindProperty("bribedHumanCountText").objectReferenceValue = humanText;
        so.FindProperty("eyeAttackSlot").objectReferenceValue = eye;
        so.FindProperty("poopBombSlot").objectReferenceValue = poop;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 프리팹 저장 + 씬에 연결
        Directory.CreateDirectory(PrefabFolder);
        AssetDatabase.Refresh();
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.UserAction);

        Undo.RegisterCreatedObjectUndo(root, "HUD 만들기");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log($"HUD를 만들고 {PrefabPath}에 저장했습니다. 씬을 저장(Ctrl+S)하세요. 플레이 중 숫자키 1~6으로 테스트할 수 있습니다.");
    }

    private static SkillSlotUI CreateSkillSlot(string name, RectTransform parent, Sprite slot, Sprite cooldown,
        TMP_FontAsset font, Vector2 position, Vector2 size)
    {
        Image slotImage = CreateImage(name, parent, slot, TopRight, position, size);

        Image overlay = CreateImage("Cooldown", slotImage.rectTransform, cooldown, TopLeft, Vector2.zero, size);
        overlay.color = new Color(0f, 0f, 0f, 0.6f);
        overlay.type = Image.Type.Filled;
        overlay.fillMethod = Image.FillMethod.Radial360;
        overlay.fillOrigin = (int)Image.Origin360.Top;
        overlay.fillClockwise = false;
        overlay.fillAmount = 0f;
        overlay.enabled = false;

        TMP_Text text = CreateText("Seconds", slotImage.rectTransform, font, 64f, TopLeft,
            new Vector2(size.x * 0.15f, -size.y * 0.25f), new Vector2(size.x * 0.75f, size.y * 0.65f));
        text.alignment = TextAlignmentOptions.Center;
        text.enabled = false;

        SkillSlotUI slotUI = slotImage.gameObject.AddComponent<SkillSlotUI>();
        SerializedObject so = new SerializedObject(slotUI);
        so.FindProperty("cooldownOverlay").objectReferenceValue = overlay;
        so.FindProperty("cooldownText").objectReferenceValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();
        return slotUI;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent, anchor, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float fontSize,
        Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent, anchor, position, size);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            text.font = font;
        }

        text.text = "0";
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Right;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static Sprite LoadSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"HUD 만들기: 이미지를 찾지 못했습니다. {path}");
            return null;
        }

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        bool needsReimport = importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single
            || importer.filterMode != FilterMode.Point
            || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.mipmapEnabled
            || settings.spriteMeshType != SpriteMeshType.FullRect;

        if (needsReimport)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
