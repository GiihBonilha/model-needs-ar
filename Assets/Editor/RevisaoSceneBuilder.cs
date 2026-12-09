using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class RevisaoSceneBuilder
{
    private static readonly Color BlueStrong = new Color32(0x38, 0x8A, 0xF8, 0xFF);
    private static readonly Color BlueLight  = new Color32(0xE8, 0xF2, 0xFF, 0xFF);
    private static readonly Color White      = Color.white;
    private static readonly Color TextDark   = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray   = new Color32(0x6B, 0x72, 0x80, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const float CardTopImg = 168f, CardBottomImg = 1500f, ScreenH = 1560f, ScreenW = 720f;

    [MenuItem("Tools/Revisao Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a RevisaoScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        // ---------- 1. Fundos (mesmo esquema da MissionScene: claro atrás + curva escura em cima) ----------
        GameObject bgLight = GetOrCreate(canvas, "BackgroundLight", typeof(Image));
        bgLight.transform.SetSiblingIndex(0);
        Stretch(bgLight.GetComponent<RectTransform>());
        bgLight.GetComponent<Image>().color = BlueLight;

        GameObject bg = GetOrCreate(canvas, "Background", typeof(Image));
        bg.transform.SetSiblingIndex(1);
        RectTransform bgRT = bg.GetComponent<RectTransform>();
        Image bgImg = bg.GetComponent<Image>();
        bool temImagemCurva = ApplySprite(bgImg, "background-top");
        if (!temImagemCurva)
        {
            SetAnchors(bgRT, 0f, 1f - CardTopImg / ScreenH, 1f, 1f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            bgImg.color = BlueStrong;
        }
        else
        {
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = false;
            bgImg.color = White;
            bgRT.anchorMin = new Vector2(0f, 1f);
            bgRT.anchorMax = new Vector2(1f, 1f);
            bgRT.pivot = new Vector2(0.5f, 1f);
            float aspect = bgImg.sprite.rect.height / bgImg.sprite.rect.width;
            bgRT.sizeDelta = new Vector2(0f, 900f * aspect);
            bgRT.anchoredPosition = Vector2.zero;
        }

        // ---------- 2. Card branco ----------
        GameObject card = GetOrCreate(canvas, "Card", typeof(Image));
        card.transform.SetSiblingIndex(2);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        SetAnchors(cardRT, 0.0444f, 1f - CardBottomImg / ScreenH, 0.9556f, 1f - CardTopImg / ScreenH);
        cardRT.offsetMin = Vector2.zero;
        cardRT.offsetMax = Vector2.zero;
        Image cardImg = card.GetComponent<Image>();
        cardImg.color = White;
        ApplySprite(cardImg, "card-rounded");

        string[] paraDentroDoCard = { "TituloText", "RevisaoScrollView" };
        foreach (string nome in paraDentroDoCard)
        {
            Transform t = canvas.Find(nome);
            if (t != null) t.SetParent(card.transform, true);
        }

        // ---------- 3. "Voltar para o resultado" (fora do card, área azul) ----------
        Transform voltarT = canvas.Find("BotaoVoltar");
        if (voltarT != null)
        {
            voltarT.SetSiblingIndex(3);
            SetAnchorsFromImg(voltarT.GetComponent<RectTransform>(), 40, 400, 60, 110);

            Image voltarFundoImg = voltarT.GetComponent<Image>();
            if (voltarFundoImg != null)
            {
                voltarFundoImg.sprite = null;
                voltarFundoImg.color = new Color(0, 0, 0, 0);
            }

            HorizontalLayoutGroup voltarLayout = voltarT.GetComponent<HorizontalLayoutGroup>();
            if (voltarLayout == null) voltarLayout = voltarT.gameObject.AddComponent<HorizontalLayoutGroup>();
            voltarLayout.childAlignment = TextAnchor.MiddleLeft;
            voltarLayout.spacing = 10;
            voltarLayout.childControlWidth = true;
            voltarLayout.childControlHeight = true;
            voltarLayout.childForceExpandWidth = false;
            voltarLayout.childForceExpandHeight = false;

            Transform voltarIconeT = voltarT.Find("Icone");
            GameObject voltarIcone = voltarIconeT != null ? voltarIconeT.gameObject
                : GetOrCreate(voltarT, "Icone", typeof(Image));
            voltarIcone.transform.SetSiblingIndex(0);
            Image voltarIconeImg = voltarIcone.GetComponent<Image>();
            if (voltarIconeImg == null) voltarIconeImg = voltarIcone.AddComponent<Image>();
            ApplySprite(voltarIconeImg, "icon-back");
            voltarIconeImg.color = White;
            voltarIconeImg.type = Image.Type.Simple;
            LayoutElement voltarIconeLE = voltarIcone.GetComponent<LayoutElement>();
            if (voltarIconeLE == null) voltarIconeLE = voltarIcone.AddComponent<LayoutElement>();
            voltarIconeLE.preferredWidth = 28f;
            voltarIconeLE.preferredHeight = 28f;

            TMP_Text voltarTxt = voltarT.GetComponentInChildren<TMP_Text>(true);
            if (voltarTxt != null)
            {
                voltarTxt.text = "Voltar para o resultado";
                voltarTxt.color = White;
                voltarTxt.fontStyle = FontStyles.Bold;
                voltarTxt.fontSize = 26;
                voltarTxt.enableWordWrapping = false;
                voltarTxt.overflowMode = TextOverflowModes.Overflow;
                LayoutElement voltarTxtLE = voltarTxt.GetComponent<LayoutElement>();
                if (voltarTxtLE == null) voltarTxtLE = voltarTxt.gameObject.AddComponent<LayoutElement>();
                voltarTxtLE.preferredWidth = 320f;
            }
        }

        // ---------- 4. "Revisão das respostas" ----------
        Transform tituloT = card.transform.Find("TituloText");
        if (tituloT != null)
        {
            TMP_Text tituloTxt = tituloT.GetComponent<TMP_Text>();
            tituloTxt.text = "Revisão das respostas";
            tituloTxt.color = TextDark;
            tituloTxt.fontStyle = FontStyles.Bold;
            tituloTxt.fontSize = 40;
            tituloTxt.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchorsInsideCard(tituloT.GetComponent<RectTransform>(), 64, 656, 224, 268);
        }

        // ---------- 5. ScrollView das perguntas ----------
        Transform scrollT = card.transform.Find("RevisaoScrollView");
        if (scrollT != null)
        {
            SetAnchorsInsideCard(scrollT.GetComponent<RectTransform>(), 64, 656, 300, CardBottomImg - 20);
            ScrollRect scrollRect = scrollT.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
                scrollRect.movementType = ScrollRect.MovementType.Elastic;
            }

            Transform contentT = FindDeepChild(scrollT, "Content");
            if (contentT != null)
            {
                VerticalLayoutGroup contentLayout = contentT.GetComponent<VerticalLayoutGroup>();
                if (contentLayout == null) contentLayout = contentT.gameObject.AddComponent<VerticalLayoutGroup>();
                RectOffset padding = contentLayout.padding;
                padding.top = 10;
                padding.bottom = 30;
                contentLayout.padding = padding;
                contentLayout.spacing = 60;
                contentLayout.childControlWidth = true;
                contentLayout.childControlHeight = false;
                contentLayout.childForceExpandWidth = true;
                contentLayout.childForceExpandHeight = false;

                ContentSizeFitter fitter = contentT.GetComponent<ContentSizeFitter>();
                if (fitter == null) fitter = contentT.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                // Altura de partida — o ContentSizeFitter recalcula isso sozinho assim que
                // as perguntas forem instanciadas em tempo real, esse valor é só o "estado
                // parado" no Editor
                RectTransform contentRT = contentT.GetComponent<RectTransform>();
                contentRT.sizeDelta = new Vector2(contentRT.sizeDelta.x, 100f);
            }
        }

        // ---------- 6. Aplica a fonte Instrument Sans em tudo ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        // Conecta o OpcaoItem.prefab automaticamente no RevisaoManager.cs
        RevisaoManager revisaoManager = canvasGO.GetComponentInChildren<RevisaoManager>(true);
        if (revisaoManager != null)
        {
            SerializedObject so = new SerializedObject(revisaoManager);
            SerializedProperty opcaoProp = so.FindProperty("opcaoItemPrefab");
            if (opcaoProp != null)
            {
                GameObject opcaoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/OpcaoItem.prefab");
                if (opcaoPrefab != null) opcaoProp.objectReferenceValue = opcaoPrefab;
            }
            AtribuirSprite(so, "fundoBranco", "opcao-bg-white");
            AtribuirSprite(so, "fundoVerde", "opcao-bg-green");
            AtribuirSprite(so, "fundoVermelho", "opcao-bg-red");
            so.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGO.GetComponent<RectTransform>());
        if (scrollT != null)
        {
            ScrollRect sr2 = scrollT.GetComponent<ScrollRect>();
            if (sr2 != null) sr2.verticalNormalizedPosition = 1f;
        }
        Debug.Log("RevisaoScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
    }

    private static void AtribuirSprite(SerializedObject so, string nomeCampo, string nomeArquivo)
    {
        SerializedProperty prop = so.FindProperty(nomeCampo);
        if (prop == null) return;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconsPath + nomeArquivo + ".png");
        if (sprite != null) prop.objectReferenceValue = sprite;
    }

    // ---------- Helpers ----------

    private static Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform result = FindDeepChild(child, name);
            if (result != null) return result;
        }
        return null;
    }

    private static GameObject GetOrCreate(Transform parent, string name, params System.Type[] components)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.gameObject;

        System.Type[] all = new System.Type[components.Length + 1];
        all[0] = typeof(RectTransform);
        components.CopyTo(all, 1);

        GameObject go = new GameObject(name, all);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
    {
        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
    }

    private static void SetAnchorsFromImg(RectTransform rt, float ximgLeft, float ximgRight, float yimgTop, float yimgBottom)
    {
        float minX = ximgLeft / ScreenW;
        float maxX = ximgRight / ScreenW;
        float maxY = 1f - yimgTop / ScreenH;
        float minY = 1f - yimgBottom / ScreenH;

        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAnchorsInsideCard(RectTransform rt, float ximgLeft, float ximgRight, float yimgTop, float yimgBottom)
    {
        const float cardLeftImg = 32f, cardRightImg = 688f;
        float cardW = cardRightImg - cardLeftImg;
        float cardH = CardBottomImg - CardTopImg;

        float minX = (ximgLeft - cardLeftImg) / cardW;
        float maxX = (ximgRight - cardLeftImg) / cardW;
        float maxY = 1f - (yimgTop - CardTopImg) / cardH;
        float minY = 1f - (yimgBottom - CardTopImg) / cardH;

        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static bool ApplySprite(Image img, string fileName)
    {
        string path = IconsPath + fileName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) return false;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.spriteBorder == Vector4.zero)
        {
            float w = sprite.rect.width;
            float h = sprite.rect.height;
            float borderSize = Mathf.Min(w, h) * 0.4f;
            importer.spriteBorder = new Vector4(borderSize, borderSize, borderSize, borderSize);
            importer.SaveAndReimport();
        }

        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        return true;
    }

    private static TMP_FontAsset LoadInstrumentSansFont()
    {
        string[] guidsRegular = AssetDatabase.FindAssets("Instrument Regular t:TMP_FontAsset");
        if (guidsRegular.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guidsRegular[0]));

        string[] guids = AssetDatabase.FindAssets("Instrument t:TMP_FontAsset");
        if (guids.Length == 0) return null;

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }
}