using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class ProfessorLoginSceneBuilder
{
    private static readonly Color BlueStrong  = new Color32(0x38, 0x8A, 0xF8, 0xFF);
    private static readonly Color BlueLight   = new Color32(0xE8, 0xF2, 0xFF, 0xFF);
    private static readonly Color White       = Color.white;
    private static readonly Color TextDark    = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color LabelGray   = new Color32(0x6B, 0x72, 0x80, 0xFF);
    private static readonly Color PlaceholderGray = new Color32(0x9B, 0xA1, 0xAE, 0xFF);
    private static readonly Color ErrorRed    = new Color32(0xEF, 0x44, 0x44, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const float CardTopImg = 96f, CardBottomImg = 940f, ScreenH = 1560f, ScreenW = 720f;

    [MenuItem("Tools/Professor Login Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a ProfessorLoginScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        // ---------- 1. Fundos (mesmo esquema do LoginScene) ----------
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

        string[] paraDentroDoCard = { "TitleText", "Subtitle", "labelPassword", "SenhaInput",
            "BotaoEntrar", "BotaoVoltar", "ErroText" };
        foreach (string nome in paraDentroDoCard)
        {
            Transform t = canvas.Find(nome);
            if (t != null) t.SetParent(card.transform, true);
        }

        // ---------- 3. Logo ----------
        GameObject logo = GetOrCreate(card.transform, "Image", typeof(Image));
        SetAnchorsInsideCard(logo.GetComponent<RectTransform>(), 64, 210, 136, 261);
        Image logoImg = logo.GetComponent<Image>();
        logoImg.preserveAspect = true;
        ApplySprite(logoImg, "logo-robot");

        // ---------- 4. Título "Acesso de Professor (a)" ----------
        Transform titleT = card.transform.Find("TitleText");
        if (titleT != null)
        {
            TMP_Text titleTxt = titleT.GetComponent<TMP_Text>();
            titleTxt.text = "Acesso de Professor (a)";
            titleTxt.color = TextDark;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.fontSize = 40;
            titleTxt.alignment = TextAlignmentOptions.TopLeft;
            titleTxt.enableWordWrapping = true;
            SetAnchorsInsideCard(titleT.GetComponent<RectTransform>(), 64, 656, 300, 350);
        }

        // Subtitle antigo não é mais usado nesse design — desativa
        Transform subtitleT = card.transform.Find("Subtitle");
        if (subtitleT != null) subtitleT.gameObject.SetActive(false);

        // ---------- 5. Label "Senha" ----------
        Transform labelT = card.transform.Find("labelPassword");
        if (labelT != null)
        {
            TMP_Text labelTxt = labelT.GetComponent<TMP_Text>();
            labelTxt.text = "Senha";
            labelTxt.color = LabelGray;
            labelTxt.fontSize = 24;
            labelTxt.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchorsInsideCard(labelT.GetComponent<RectTransform>(), 64, 656, 366, 398);
        }

        // ---------- 6. Campo de senha (com ícone de olho pra mostrar/ocultar) ----------
        Transform senhaT = card.transform.Find("SenhaInput");
        TMP_InputField senhaInputField = null;
        if (senhaT != null)
        {
            SetAnchorsInsideCard(senhaT.GetComponent<RectTransform>(), 64, 656, 418, 497);
            Image senhaImg = senhaT.GetComponent<Image>();
            ApplySprite(senhaImg, "input-rounded");

            senhaInputField = senhaT.GetComponent<TMP_InputField>();
            if (senhaInputField != null)
            {
                senhaInputField.contentType = TMP_InputField.ContentType.Password;
                senhaInputField.characterLimit = 0;
            }

            Transform placeholderT = FindDeepChild(senhaT, "Placeholder");
            if (placeholderT != null)
            {
                TMP_Text ph = placeholderT.GetComponent<TMP_Text>();
                if (ph != null)
                {
                    ph.text = "Informe sua senha";
                    ph.fontStyle = FontStyles.Normal;
                    ph.color = PlaceholderGray;
                }
            }

            Transform textoDigitadoT = FindDeepChild(senhaT, "Text");
            if (textoDigitadoT != null)
            {
                TMP_Text txt = textoDigitadoT.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    txt.fontStyle = FontStyles.Normal;
                    txt.color = PlaceholderGray;
                }
            }

            // Espaço à direita reservado pro ícone de olho
            Transform textAreaT = senhaT.Find("Text Area");
            if (textAreaT != null)
            {
                RectTransform textAreaRT = textAreaT.GetComponent<RectTransform>();
                textAreaRT.offsetMax = new Vector2(-56f, textAreaRT.offsetMax.y);
            }

            // Ícone de olho — clique alterna mostrar/ocultar a senha (ligado no MostrarSenhaToggle.cs)
            GameObject olhoIcone = GetOrCreate(senhaT, "BotaoMostrarSenha", typeof(Button), typeof(Image));
            RectTransform olhoRT = olhoIcone.GetComponent<RectTransform>();
            olhoRT.anchorMin = new Vector2(1f, 0.5f);
            olhoRT.anchorMax = new Vector2(1f, 0.5f);
            olhoRT.pivot = new Vector2(1f, 0.5f);
            olhoRT.sizeDelta = new Vector2(36f, 36f);
            olhoRT.anchoredPosition = new Vector2(-16f, 0f);
            Image olhoImg = olhoIcone.GetComponent<Image>();
            ApplySprite(olhoImg, "icon-eye");
            olhoImg.type = Image.Type.Simple;
            olhoImg.color = LabelGray;
        }

        // ---------- 7. Texto de erro (senha incorreta) ----------
        Transform erroT = card.transform.Find("ErroText");
        if (erroT != null)
        {
            TMP_Text erroTxt = erroT.GetComponent<TMP_Text>();
            erroTxt.text = "Senha incorreta. Tente novamente.";
            erroTxt.color = ErrorRed;
            erroTxt.fontSize = 20;
            erroTxt.alignment = TextAlignmentOptions.TopLeft;
            SetAnchorsInsideCard(erroT.GetComponent<RectTransform>(), 64, 656, 505, 530);
        }

        // ---------- 8. Botão "Entrar" ----------
        Transform entrarT = card.transform.Find("BotaoEntrar");
        if (entrarT != null)
        {
            SetAnchorsInsideCard(entrarT.GetComponent<RectTransform>(), 64, 656, 550, 645);
            Image entrarImg = entrarT.GetComponent<Image>();
            ApplySprite(entrarImg, "button-pill-filled");
            Color corBotao = BlueStrong;
            corBotao.a = 0.3f; // estado inicial claro, igual no login do aluno
            entrarImg.color = corBotao;

            TMP_Text entrarTxt = entrarT.GetComponentInChildren<TMP_Text>(true);
            if (entrarTxt != null)
            {
                entrarTxt.gameObject.SetActive(true);
                entrarTxt.text = "Entrar";
                entrarTxt.color = White;
                entrarTxt.fontStyle = FontStyles.Bold;
                entrarTxt.fontSize = 28;
            }
        }

        // ---------- 9. "Esqueceu sua senha? Recupere aqui" ----------
        GameObject esqueceuRow = GetOrCreate(card.transform, "EsqueceuRow", typeof(HorizontalLayoutGroup));
        SetAnchorsInsideCard(esqueceuRow.GetComponent<RectTransform>(), 64, 656, 685, 710);
        HorizontalLayoutGroup hlg = esqueceuRow.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 6;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject esqueceuLabel = GetOrCreate(esqueceuRow.transform, "EsqueceuLabel", typeof(TextMeshProUGUI));
        TMP_Text esqTxt = esqueceuLabel.GetComponent<TMP_Text>();
        esqTxt.text = "Esqueceu sua senha?";
        esqTxt.color = LabelGray;
        esqTxt.fontSize = 22;

        GameObject recupereBtn = GetOrCreate(esqueceuRow.transform, "RecupereAquiButton", typeof(Button), typeof(TextMeshProUGUI));
        Image recImg = recupereBtn.GetComponent<Image>();
        if (recImg != null) recImg.color = new Color(0, 0, 0, 0);
        TMP_Text recTxt = recupereBtn.GetComponent<TMP_Text>();
        recTxt.text = "Recupere aqui";
        recTxt.color = BlueStrong;
        recTxt.fontStyle = FontStyles.Underline;
        recTxt.fontSize = 22;
        // Sem funcionalidade de verdade ainda — só o visual, como combinado no login do aluno

        // ---------- 10. Divisor "ou" ----------
        GameObject divRow = GetOrCreate(card.transform, "DivisorOu", typeof(HorizontalLayoutGroup));
        SetAnchorsInsideCard(divRow.GetComponent<RectTransform>(), 64, 656, 758, 775);
        HorizontalLayoutGroup dlg = divRow.GetComponent<HorizontalLayoutGroup>();
        dlg.childAlignment = TextAnchor.MiddleCenter;
        dlg.spacing = 12;
        dlg.childControlWidth = true;
        dlg.childControlHeight = true;
        dlg.childForceExpandWidth = false;
        dlg.childForceExpandHeight = false;

        GameObject textoOu = GetOrCreate(divRow.transform, "TextoOu", typeof(TextMeshProUGUI));
        TMP_Text ouTxt = textoOu.GetComponent<TMP_Text>();
        ouTxt.text = "ou";
        ouTxt.color = LabelGray;
        ouTxt.fontSize = 22;

        // ---------- 11. Botão outline "Voltar ao acesso de aluno" ----------
        Transform voltarT = card.transform.Find("BotaoVoltar");
        if (voltarT != null)
        {
            SetAnchorsInsideCard(voltarT.GetComponent<RectTransform>(), 64, 656, 820, 915);
            Image voltarImg = voltarT.GetComponent<Image>();
            bool temOutline = ApplySprite(voltarImg, "button-pill-outline");
            if (!temOutline)
            {
                voltarImg.color = White;
                ApplySprite(voltarImg, "button-pill-filled");
                Outline outline = voltarT.GetComponent<Outline>();
                if (outline == null) outline = voltarT.gameObject.AddComponent<Outline>();
                outline.effectColor = BlueStrong;
                outline.effectDistance = new Vector2(1, -1);
            }
            else
            {
                voltarImg.color = White;
            }

            TMP_Text voltarTxt = voltarT.GetComponentInChildren<TMP_Text>(true);
            if (voltarTxt != null)
            {
                voltarTxt.gameObject.SetActive(true);
                voltarTxt.text = "Voltar ao acesso de aluno";
                voltarTxt.color = BlueStrong;
                voltarTxt.fontStyle = FontStyles.Bold;
                voltarTxt.fontSize = 26;
            }
        }

        // ---------- 12. Rodapé (versão + direitos) ----------
        GameObject versaoText = GetOrCreate(canvas, "VersaoText", typeof(TextMeshProUGUI));
        RectTransform versaoRT = versaoText.GetComponent<RectTransform>();
        SetAnchors(versaoRT, 0f, 0f, 1f, 0f);
        versaoRT.pivot = new Vector2(0.5f, 0f);
        versaoRT.anchoredPosition = new Vector2(0f, 84f);
        versaoRT.sizeDelta = new Vector2(0f, 30f);
        TMP_Text versaoTxt = versaoText.GetComponent<TMP_Text>();
        versaoTxt.text = "Versão 1.5";
        versaoTxt.color = TextDark;
        versaoTxt.fontStyle = FontStyles.Bold;
        versaoTxt.fontSize = 26;
        versaoTxt.alignment = TextAlignmentOptions.Center;

        GameObject direitosText = GetOrCreate(canvas, "DireitosText", typeof(TextMeshProUGUI));
        RectTransform direitosRT = direitosText.GetComponent<RectTransform>();
        SetAnchors(direitosRT, 0f, 0f, 1f, 0f);
        direitosRT.pivot = new Vector2(0.5f, 0f);
        direitosRT.anchoredPosition = new Vector2(0f, 51f);
        direitosRT.sizeDelta = new Vector2(0f, 30f);
        TMP_Text direitosTxt = direitosText.GetComponent<TMP_Text>();
        direitosTxt.text = "Todos os direitos reservados. RE4AI-AR©";
        direitosTxt.color = LabelGray;
        direitosTxt.fontSize = 24;
        direitosTxt.alignment = TextAlignmentOptions.Center;

        // ---------- 13. Conecta o toggle de mostrar/ocultar senha ----------
        ProfessorLoginManager professorManager = canvasGO.GetComponentInChildren<ProfessorLoginManager>(true);
        if (professorManager != null && senhaT != null)
        {
            Transform olhoT = senhaT.Find("BotaoMostrarSenha");
            if (olhoT != null)
            {
                MostrarSenhaToggle toggle = olhoT.GetComponent<MostrarSenhaToggle>();
                if (toggle == null) toggle = olhoT.gameObject.AddComponent<MostrarSenhaToggle>();

                SerializedObject so = new SerializedObject(toggle);
                SerializedProperty inputProp = so.FindProperty("senhaInput");
                if (inputProp != null) inputProp.objectReferenceValue = senhaInputField;
                SerializedProperty iconProp = so.FindProperty("icone");
                if (iconProp != null) iconProp.objectReferenceValue = olhoT.GetComponent<Image>();
                SerializedProperty abertoProp = so.FindProperty("iconeOlhoAberto");
                if (abertoProp != null) abertoProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconsPath + "icon-eye.png");
                SerializedProperty fechadoProp = so.FindProperty("iconeOlhoFechado");
                if (fechadoProp != null) fechadoProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(IconsPath + "icon-eye-off.png");
                so.ApplyModifiedProperties();
            }
        }

        // ---------- 14. Aplica a fonte Instrument Sans em tudo ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGO.GetComponent<RectTransform>());
        Debug.Log("ProfessorLoginScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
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