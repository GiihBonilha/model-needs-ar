using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class ResultSceneBuilder
{
    private static readonly Color BlueStrong = new Color32(0x38, 0x8A, 0xF8, 0xFF); // #388AF8
    private static readonly Color BlueLight  = new Color32(0xE8, 0xF2, 0xFF, 0xFF); // #E8F2FF
    private static readonly Color White      = Color.white;
    private static readonly Color TextDark   = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray   = new Color32(0x6B, 0x72, 0x80, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const float CardTopImg = 64f, CardBottomImg = 1204f, ScreenH = 1560f, ScreenW = 720f;

    [MenuItem("Tools/Result Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a ResultScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        // ---------- 1. Fundo — azul sólido único, mesmo esquema da Briefing ----------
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

        // Tudo fica dentro do card
        string[] paraDentroDoCard = { "TitleText", "BotaoRanking", "ScoreText", "ComboText",
            "FeedbackText", "ConcludeButton", "BotaoRevisao" };
        foreach (string nome in paraDentroDoCard)
        {
            Transform t = canvas.Find(nome);
            if (t != null) t.SetParent(card.transform, true);
        }

        // ---------- 3. "Resultado final" (título, esquerda) ----------
        Transform titleT = card.transform.Find("TitleText");
        if (titleT != null)
        {
            TMP_Text titleTxt = titleT.GetComponent<TMP_Text>();
            titleTxt.text = "Resultado final";
            titleTxt.color = TextDark;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.fontSize = 52;
            titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
            titleTxt.enableWordWrapping = false;
            titleTxt.overflowMode = TextOverflowModes.Overflow;

            // Vertical: mesma faixa de antes. Horizontal: esticado (0 a 1) com
            // Left 58 / Right -58, igual você mediu no Inspector
            RectTransform titleRT = titleT.GetComponent<RectTransform>();
            SetAnchorsInsideCard(titleRT, 32, 400, 120, 165); // define a faixa vertical primeiro
            titleRT.anchorMin = new Vector2(0f, titleRT.anchorMin.y);
            titleRT.anchorMax = new Vector2(1f, titleRT.anchorMax.y);
            titleRT.offsetMin = new Vector2(32f, titleRT.offsetMin.y);   // Left
            titleRT.offsetMax = new Vector2(58f, titleRT.offsetMax.y);   // Right -58 → offsetMax.x = +58
        }

        // ---------- 4. "Ir para o ranking" (ícone + texto, direita) ----------
        Transform rankingT = card.transform.Find("BotaoRanking");
        if (rankingT != null)
        {
            SetAnchorsInsideCard(rankingT.GetComponent<RectTransform>(), 418, 688, 120, 165);

            Image rankingFundoImg = rankingT.GetComponent<Image>();
            if (rankingFundoImg != null)
            {
                rankingFundoImg.sprite = null;
                rankingFundoImg.color = new Color(0, 0, 0, 0); // transparente
            }

            HorizontalLayoutGroup rankingLayout = rankingT.GetComponent<HorizontalLayoutGroup>();
            if (rankingLayout == null) rankingLayout = rankingT.gameObject.AddComponent<HorizontalLayoutGroup>();
            rankingLayout.childAlignment = TextAnchor.MiddleRight;
            rankingLayout.spacing = 14;
            rankingLayout.childControlWidth = true;
            rankingLayout.childControlHeight = true;
            rankingLayout.childForceExpandWidth = false;
            rankingLayout.childForceExpandHeight = false;

            Transform rankingIconeT = rankingT.Find("Icone");
            GameObject rankingIcone = rankingIconeT != null ? rankingIconeT.gameObject
                : GetOrCreate(rankingT, "Icone", typeof(Image));
            rankingIcone.transform.SetSiblingIndex(0); // ícone antes do texto
            Image rankingIconeImg = rankingIcone.GetComponent<Image>();
            if (rankingIconeImg == null) rankingIconeImg = rankingIcone.AddComponent<Image>();
            ApplySprite(rankingIconeImg, "icon-rank-result");
            rankingIconeImg.color = TextDark;
            LayoutElement rankingIconeLE = rankingIcone.GetComponent<LayoutElement>();
            if (rankingIconeLE == null) rankingIconeLE = rankingIcone.AddComponent<LayoutElement>();
            rankingIconeLE.preferredWidth = 34f;
            rankingIconeLE.preferredHeight = 34f;

            TMP_Text rankingTxt = rankingT.GetComponentInChildren<TMP_Text>(true);
            if (rankingTxt != null)
            {
                rankingTxt.gameObject.SetActive(true);
                rankingTxt.text = "Ir para o ranking";
                rankingTxt.color = TextDark;
                rankingTxt.fontStyle = FontStyles.Bold;
                rankingTxt.fontSize = 28;
                rankingTxt.enableWordWrapping = false;
                rankingTxt.overflowMode = TextOverflowModes.Overflow;
                LayoutElement rankingTxtLE = rankingTxt.GetComponent<LayoutElement>();
                if (rankingTxtLE == null) rankingTxtLE = rankingTxt.gameObject.AddComponent<LayoutElement>();
                rankingTxtLE.preferredWidth = 190f;
            }
        }

        // ---------- 5. Troféu — usa o "Image" que já existia direto no Canvas
        // (em vez do TrophyCircle+Icon que eu tinha criado do zero) ----------
        Transform trophyImgT = canvas.Find("Image");
        if (trophyImgT != null)
        {
            trophyImgT.SetParent(card.transform, true);
            RectTransform trophyRT = trophyImgT.GetComponent<RectTransform>();
            trophyRT.anchorMin = new Vector2(0.5f, 0f);
            trophyRT.anchorMax = new Vector2(0.5f, 0f);
            trophyRT.pivot = new Vector2(0.5f, 0f);
            trophyRT.sizeDelta = new Vector2(430f, 435f);
            trophyRT.anchoredPosition = new Vector2(0f, 759f);
            Image trophyImg = trophyImgT.GetComponent<Image>();
            trophyImg.preserveAspect = true;
            ApplySprite(trophyImg, "trophy-icon"); // ainda não existe — você vai exportar depois
        }

        // ---------- 6. "5 acertos de 5" ----------
        Transform scoreT = card.transform.Find("ScoreText");
        if (scoreT != null)
        {
            TMP_Text scoreTxt = scoreT.GetComponent<TMP_Text>();
            scoreTxt.color = TextDark;
            scoreTxt.fontStyle = FontStyles.Bold;
            scoreTxt.fontSize = 48;
            scoreTxt.alignment = TextAlignmentOptions.Top;
            SetAnchorsInsideCard(scoreT.GetComponent<RectTransform>(), 32, 688, 650, 710);
        }

        // ---------- 7. Combo ("🔥 2 acertos seguidos!") ----------
        Transform comboT = card.transform.Find("ComboText");
        if (comboT != null)
        {
            TMP_Text comboTxt = comboT.GetComponent<TMP_Text>();
            comboTxt.color = TextDark;
            comboTxt.fontStyle = FontStyles.Bold;
            comboTxt.fontSize = 30;
            comboTxt.alignment = TextAlignmentOptions.Top;
            SetAnchorsInsideCard(comboT.GetComponent<RectTransform>(), 32, 688, 715, 758);
        }

        // ---------- 8. Parágrafo de feedback ----------
        Transform feedbackT = card.transform.Find("FeedbackText");
        if (feedbackT != null)
        {
            TMP_Text feedbackTxt = feedbackT.GetComponent<TMP_Text>();
            feedbackTxt.color = TextGray;
            feedbackTxt.fontSize = 32;
            feedbackTxt.alignment = TextAlignmentOptions.Top;
            feedbackTxt.enableWordWrapping = true;

            RectTransform feedbackRT = feedbackT.GetComponent<RectTransform>();
            SetAnchorsInsideCard(feedbackRT, 64, 656, 770, 940);
        }

        // ---------- 9. Botão "Voltar para missões" ----------
        Transform concludeT = card.transform.Find("ConcludeButton");
        if (concludeT != null)
        {
            SetAnchorsInsideCard(concludeT.GetComponent<RectTransform>(), 64, 656, 940, 1050);
            Image concludeImg = concludeT.GetComponent<Image>();
            // A imagem que você importou já vem com a cor certa — não tinge (branco = sem alterar)
            concludeImg.color = White;
            ApplySprite(concludeImg, "button-pill-filled");

            TMP_Text concludeTxt = concludeT.GetComponentInChildren<TMP_Text>(true);
            if (concludeTxt != null)
            {
                concludeTxt.gameObject.SetActive(true);
                concludeTxt.text = "Voltar para missões";
                concludeTxt.color = White;
                concludeTxt.fontStyle = FontStyles.Bold;
                concludeTxt.fontSize = 34;
                concludeTxt.alignment = TextAlignmentOptions.Center;
            }
        }

        // ---------- 10. Botão "Revisar respostas" (outline) — reaproveita o mesmo
        // esquema do botão "Entre como Professor" do login ----------
        Transform revisaoT = card.transform.Find("BotaoRevisao");
        if (revisaoT != null)
        {
            SetAnchorsInsideCard(revisaoT.GetComponent<RectTransform>(), 64, 656, 1068, 1160);
            Image revisaoImg = revisaoT.GetComponent<Image>();
            bool temImagemOutline = ApplySprite(revisaoImg, "button-pill-outline");
            if (!temImagemOutline)
            {
                revisaoImg.color = White;
                ApplySprite(revisaoImg, "button-pill-filled");
            }
            else
            {
                revisaoImg.color = White;
            }

            TMP_Text revisaoTxt = revisaoT.GetComponentInChildren<TMP_Text>(true);
            if (revisaoTxt != null)
            {
                revisaoTxt.gameObject.SetActive(true);
                revisaoTxt.text = "Revisar respostas";
                revisaoTxt.color = BlueStrong;
                revisaoTxt.alignment = TextAlignmentOptions.Center;
                revisaoTxt.fontStyle = FontStyles.Bold;
                revisaoTxt.fontSize = 34;

                // Esticado horizontalmente com Left -108.9 / Right 7.62, igual você mediu
                RectTransform revisaoTxtRT = revisaoTxt.GetComponent<RectTransform>();
                revisaoTxtRT.anchorMin = new Vector2(0f, revisaoTxtRT.anchorMin.y);
                revisaoTxtRT.anchorMax = new Vector2(1f, revisaoTxtRT.anchorMax.y);
                revisaoTxtRT.offsetMin = new Vector2(-108.9f, revisaoTxtRT.offsetMin.y); // Left
                revisaoTxtRT.offsetMax = new Vector2(-7.62f, revisaoTxtRT.offsetMax.y);  // Right 7.62 → offsetMax.x = -7.62
            }

            // Sobra de ícone da cena original (não existe mais no design) — apaga
            Transform revisaoIconeT = revisaoT.Find("Icone");
            if (revisaoIconeT == null) revisaoIconeT = revisaoT.Find("Image");
            if (revisaoIconeT != null) revisaoIconeT.gameObject.SetActive(false);
        }

        // ---------- 11. Aplica a fonte Instrument Sans em tudo ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGO.GetComponent<RectTransform>());
        Debug.Log("ResultScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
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