using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class BriefingSceneBuilder
{
    private static readonly Color BlueStrong = new Color32(0x38, 0x8A, 0xF8, 0xFF); // #388AF8
    private static readonly Color BlueLight  = new Color32(0xE8, 0xF2, 0xFF, 0xFF); // #E8F2FF
    private static readonly Color White      = Color.white;
    private static readonly Color TextDark   = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray   = new Color32(0x6B, 0x72, 0x80, 0xFF);
    private static readonly Color YellowBtn  = new Color32(0xFE, 0xCE, 0x30, 0xFF); // #FECE30

    private const string IconsPath = "Assets/UI/Icons/";
    private const float CardTopImg = 168f, CardBottomImg = 1172f, ScreenH = 1560f, ScreenW = 720f;

    [MenuItem("Tools/Briefing Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a BriefingScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        // Sobra antiga da cena original — some com ela (era ela aparecendo duplicada/errada
        // atrás do ícone da missão)
        Transform exampleT = canvas.Find("example");
        if (exampleT != null) exampleT.gameObject.SetActive(false);

        // ---------- 1. Fundo — TUDO azul escuro sólido, sem divisão de cor ----------
        GameObject bg = GetOrCreate(canvas, "Background", typeof(Image));
        bg.transform.SetSiblingIndex(0);
        Stretch(bg.GetComponent<RectTransform>());
        Image bgImg = bg.GetComponent<Image>();
        bgImg.sprite = null;
        bgImg.color = BlueStrong;

        // ---------- 2. Card branco ----------
        GameObject card = GetOrCreate(canvas, "Card", typeof(Image));
        card.transform.SetSiblingIndex(1);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        SetAnchors(cardRT, 0.0444f, 1f - CardBottomImg / ScreenH, 0.9556f, 1f - CardTopImg / ScreenH);
        cardRT.offsetMin = Vector2.zero;
        cardRT.offsetMax = Vector2.zero;
        Image cardImg = card.GetComponent<Image>();
        cardImg.color = White;
        ApplySprite(cardImg, "card-rounded");

        // Título, subtítulo e texto do briefing ficam dentro do card
        string[] paraDentroDoCard = { "TitleText", "Subtitle", "BriefingText", "EnterARButton" };
        foreach (string nome in paraDentroDoCard)
        {
            Transform t = canvas.Find(nome);
            if (t != null) t.SetParent(card.transform, true);
        }

        // ---------- 3. "Voltar" (fica FORA do card, na área azul) ----------
        Transform voltarT = canvas.Find("VoltarBotao");
        if (voltarT != null)
        {
            voltarT.SetSiblingIndex(2);
            SetAnchorsFromImg(voltarT.GetComponent<RectTransform>(), 40, 220, 60, 110);

            Image voltarFundoImg = voltarT.GetComponent<Image>();
            if (voltarFundoImg != null)
            {
                voltarFundoImg.sprite = null;
                voltarFundoImg.color = new Color(0, 0, 0, 0); // transparente — só a área clicável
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
            voltarIcone.transform.SetSiblingIndex(0); // ícone antes do texto (esquerda)
            Image voltarIconeImg = voltarIcone.GetComponent<Image>();
            if (voltarIconeImg == null) voltarIconeImg = voltarIcone.AddComponent<Image>();
            ApplySprite(voltarIconeImg, "icon-back");
            voltarIconeImg.color = White;
            LayoutElement voltarIconeLE = voltarIcone.GetComponent<LayoutElement>();
            if (voltarIconeLE == null) voltarIconeLE = voltarIcone.AddComponent<LayoutElement>();
            voltarIconeLE.preferredWidth = 30f;
            voltarIconeLE.preferredHeight = 30f;

            TMP_Text voltarTxt = voltarT.GetComponentInChildren<TMP_Text>(true);
            if (voltarTxt != null)
            {
                voltarTxt.text = "Voltar";
                voltarTxt.color = White;
                voltarTxt.fontStyle = FontStyles.Bold;
                voltarTxt.fontSize = 34;
                voltarTxt.enableWordWrapping = false;
                voltarTxt.overflowMode = TextOverflowModes.Overflow;
                LayoutElement voltarTxtLE = voltarTxt.GetComponent<LayoutElement>();
                if (voltarTxtLE == null) voltarTxtLE = voltarTxt.gameObject.AddComponent<LayoutElement>();
                voltarTxtLE.preferredWidth = 100f;
            }
        }

        // ---------- 4. "Missão 1" (label pequeno) ----------
        Transform subtitleT = card.transform.Find("Subtitle");
        if (subtitleT != null)
        {
            TMP_Text subTxt = subtitleT.GetComponent<TMP_Text>();
            subTxt.text = "Missão 1";
            subTxt.color = TextGray;
            subTxt.fontSize = 32;
            subTxt.fontStyle = FontStyles.Normal;
            subTxt.alignment = TextAlignmentOptions.TopLeft;
            SetAnchorsInsideCard(subtitleT.GetComponent<RectTransform>(), 64, 656, 220, 254);
        }

        // ---------- 5. "Model Needs" (título) ----------
        Transform titleT = card.transform.Find("TitleText");
        if (titleT != null)
        {
            TMP_Text titleTxt = titleT.GetComponent<TMP_Text>();
            titleTxt.text = "Model Needs";
            titleTxt.color = TextDark;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.fontSize = 52;
            titleTxt.alignment = TextAlignmentOptions.TopLeft;
            SetAnchorsInsideCard(titleT.GetComponent<RectTransform>(), 64, 656, 250, 300);
        }

        // ---------- 6. Ícone da missão — imagem direta, sem caixinha (mesma correção
        // que fizemos na MissionScene: a caixa deformava a imagem) ----------
        Transform iconBoxAntigo = card.transform.Find("IconBox");
        if (iconBoxAntigo != null) iconBoxAntigo.gameObject.SetActive(false); // só desativa, não apaga

        GameObject iconImg = GetOrCreate(card.transform, "Image", typeof(Image));
        iconImg.SetActive(true);
        RectTransform iconImgRT = iconImg.GetComponent<RectTransform>();
        SetAnchorsInsideCard(iconImgRT, 64, 656, 332, 736); // mesma posição que a IconBox ocupava
        Image iconImgImg = iconImg.GetComponent<Image>();
        iconImgImg.preserveAspect = true;
        ApplySprite(iconImgImg, "mission-icon-1-briefing");

        // ---------- 7. "Descrição do cenário" + parágrafo ----------
        GameObject descLabel = GetOrCreate(card.transform, "DescricaoLabel", typeof(TextMeshProUGUI));
        SetAnchorsInsideCard(descLabel.GetComponent<RectTransform>(), 64, 656, 770, 800);
        TMP_Text descLabelTxt = descLabel.GetComponent<TMP_Text>();
        descLabelTxt.text = "Descrição do cenário";
        descLabelTxt.color = TextGray;
        descLabelTxt.fontSize = 30;

        Transform briefingT = card.transform.Find("BriefingText");
        if (briefingT != null)
        {
            TMP_Text briefingTxt = briefingT.GetComponent<TMP_Text>();
            briefingTxt.text = "Você acaba de ser contratado como engenheiro de requisitos de uma " +
                "startup que está desenvolvendo um Sistema Inteligente de Planejamento de Refeições " +
                "Sustentáveis com IA.";
            briefingTxt.color = TextDark;
            briefingTxt.fontSize = 34;
            briefingTxt.alignment = TextAlignmentOptions.TopLeft;
            briefingTxt.enableWordWrapping = true;
            SetAnchorsInsideCard(briefingT.GetComponent<RectTransform>(), 64, 656, 806, 1010);
        }

        // ---------- 8. Botão "Iniciar missão" ----------
        Transform enterT = card.transform.Find("EnterARButton");
        if (enterT != null)
        {
            SetAnchorsInsideCard(enterT.GetComponent<RectTransform>(), 64, 656, 1036, 1132);
            Image enterImg = enterT.GetComponent<Image>();

            bool temImagemPronta = ApplySprite(enterImg, "button-iniciar-missao");
            TMP_Text enterTxt = enterT.GetComponentInChildren<TMP_Text>(true); // true = acha mesmo desativado

            if (temImagemPronta)
            {
                // Imagem já vem pronta (cor + formato) — não tinge
                enterImg.color = White;
                enterImg.type = Image.Type.Simple;
            }
            else
            {
                // Ainda não importou a imagem — usa o fallback (pill tingida de amarelo)
                enterImg.color = YellowBtn;
                ApplySprite(enterImg, "button-pill-filled");
            }

            // Texto sempre visível por padrão — se a imagem já vier com o texto desenhado
            // dentro dela, me avisa que aí eu desativo isso pra não duplicar
            if (enterTxt != null)
            {
                enterTxt.gameObject.SetActive(true);
                enterTxt.text = "Iniciar missão";
                enterTxt.color = TextDark;
                enterTxt.fontStyle = FontStyles.Bold;
                enterTxt.fontSize = 36;
            }
        }

        // ---------- 9. Aplica a fonte Instrument Sans em tudo ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGO.GetComponent<RectTransform>());
        Debug.Log("BriefingScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
    }

    // ---------- Helpers ----------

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