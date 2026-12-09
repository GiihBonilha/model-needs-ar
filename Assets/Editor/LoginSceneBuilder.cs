using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class LoginSceneBuilder
{
    // ---------- Cores (extraídas do design do Figma) ----------
    private static readonly Color BlueStrong      = new Color32(0x38, 0x8A, 0xF8, 0xFF); // #388AF8
    private static readonly Color BlueLight       = new Color32(0xE8, 0xF2, 0xFF, 0xFF); // #E8F2FF
    private static readonly Color White           = Color.white;
    private static readonly Color TextDark        = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray        = new Color32(0x88, 0x88, 0x88, 0xFF);
    private static readonly Color LineGray        = new Color32(0xD0, 0xD0, 0xD0, 0xFF);
    private static readonly Color ButtonLightBlue = new Color32(0xA8, 0xCD, 0xF9, 0xFF);
    private static readonly Color LabelGray       = new Color32(0x6B, 0x72, 0x80, 0xFF); // #6B7280
    private static readonly Color PlaceholderGray = new Color32(0x9B, 0xA1, 0xAE, 0xFF); // #9BA1AE

    private const string IconsPath = "Assets/UI/Icons/";

    [MenuItem("Tools/Login Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a LoginScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;

        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();
        if (instrumentSans == null)
        {
            Debug.LogWarning("Fonte 'Instrument Sans' não encontrada como TMP Font Asset no projeto. " +
                "A tela vai ser montada com a fonte padrão até você gerar o Font Asset (veja instruções).");
        }

        // ---------- 1. Fundo azul claro (cobre a tela inteira, fica embaixo de tudo) ----------
        GameObject bgLight = GetOrCreate(canvas, "BackgroundLight", typeof(Image));
        bgLight.transform.SetSiblingIndex(0);
        Stretch(bgLight.GetComponent<RectTransform>());
        bgLight.GetComponent<Image>().color = BlueLight;

        // ---------- 2. Fundo azul forte com a curva (fica por cima do claro, só na parte de cima) ----------
        GameObject bg = GetOrCreate(canvas, "Background", typeof(Image));
        bg.transform.SetSiblingIndex(1);
        Image bgImg = bg.GetComponent<Image>();
        RectTransform bgRT = bg.GetComponent<RectTransform>();
        bool temImagemCurva = ApplySprite(bgImg, "background-top");

        if (!temImagemCurva)
        {
            // Fallback: se a imagem ainda não foi importada, mantém o retângulo azul liso cobrindo só o topo
            Stretch(bgRT);
            SetAnchors(bgRT, 0f, 0.7013f, 1f, 1f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            bgImg.color = BlueStrong;
        }
        else
        {
            // Ancora no topo, largura = tela inteira, altura = calculada pela proporção real do PNG
            // (assim a curva não é esmagada nem esticada, fica com a forma exata que você desenhou no Figma)
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = false;
            bgImg.color = White; // não tinta a imagem, mantém a cor própria do PNG

            bgRT.anchorMin = new Vector2(0f, 1f);
            bgRT.anchorMax = new Vector2(1f, 1f);
            bgRT.pivot = new Vector2(0.5f, 1f);

            float aspect = bgImg.sprite.rect.height / bgImg.sprite.rect.width;
            float alturaNaTela = 900f * aspect; // largura de referência ajustada (900, não 1080)
            bgRT.sizeDelta = new Vector2(0f, alturaNaTela);
            bgRT.anchoredPosition = Vector2.zero;
        }

        // ---------- 3. Card branco ----------
        GameObject card = GetOrCreate(canvas, "Card", typeof(Image));
        card.transform.SetSiblingIndex(2);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        SetAnchors(cardRT, 0.0444f, 0.2987f, 0.9556f, 0.9385f);
        cardRT.offsetMin = Vector2.zero;
        cardRT.offsetMax = Vector2.zero;
        Image cardImg = card.GetComponent<Image>();
        cardImg.color = White;
        ApplySprite(cardImg, "card-rounded");

        // Reparenta os elementos que já existiam na cena pra dentro do Card,
        // preservando os componentes (LoginManager continua referenciando eles normalmente)
        string[] existentes = {
            "TitleText", "Subtitle", "LabelUser", "EmailInputField",
            "LabelClass", "TurmaDropdown", "LoginButton", "BotaoProfessor", "FeedbackText"
        };
        foreach (string nome in existentes)
        {
            Transform t = canvas.Find(nome);
            if (t != null) t.SetParent(card.transform, true);
        }

        // ---------- 4. Logo ----------
        GameObject logo = GetOrCreate(card.transform, "LogoRobot", typeof(Image));
        RectTransform logoRT = logo.GetComponent<RectTransform>();
        SetAnchorsInsideCard(logoRT, 64, 210, 134, 276); // x1,x2,yTop,yBottom (coords da imagem 720x1560)
        Image logoImg = logo.GetComponent<Image>();
        logoImg.preserveAspect = true;
        ApplySprite(logoImg, "logo-robot");

        // ---------- 5. Título ----------
        Transform titleT = card.transform.Find("TitleText");
        if (titleT != null)
        {
            TMP_Text title = titleT.GetComponent<TMP_Text>();
            title.text = "Acesse sua conta";
            title.color = TextDark;
            title.fontStyle = FontStyles.Bold;
            title.fontSize = 45;
            title.alignment = TextAlignmentOptions.Left;
            SetAnchorsInsideCard(titleT.GetComponent<RectTransform>(), 64, 656, 310, 336);
        }

        // Subtitle antigo ("Login - Aluno") não é mais usado — desativa em vez de deletar
        Transform subtitleT = card.transform.Find("Subtitle");
        if (subtitleT != null) subtitleT.gameObject.SetActive(false);

        // ---------- 6. Label + campo de usuário ----------
        Transform labelUserT = card.transform.Find("LabelUser");
        if (labelUserT != null)
        {
            TMP_Text lbl = labelUserT.GetComponent<TMP_Text>();
            lbl.text = "Usuário ou E-mail";
            lbl.color = LabelGray;
            lbl.fontSize = 26;
            lbl.enableAutoSizing = false;
            lbl.overflowMode = TextOverflowModes.Overflow;
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchorsInsideCard(labelUserT.GetComponent<RectTransform>(), 64, 656, 324, 396);
        }

        Transform inputT = card.transform.Find("EmailInputField");
        if (inputT != null)
        {
            SetAnchorsInsideCard(inputT.GetComponent<RectTransform>(), 64, 656, 418, 497);
            Image inputImg = inputT.GetComponent<Image>();
            ApplySprite(inputImg, "input-rounded");

            // A "Text Area" (onde o texto digitado e o placeholder vivem) estava com uma
            // âncora esquerda em 12.7%, sobrando uma margem enorme vazia. Corrige pra uma
            // margem normal, proporcional à altura do campo.
            Transform textArea = inputT.Find("Text Area");
            if (textArea != null)
            {
                RectTransform textAreaRT = textArea.GetComponent<RectTransform>();
                textAreaRT.anchorMin = new Vector2(0.04f, 0f);
                textAreaRT.anchorMax = new Vector2(1f, 1f);
                textAreaRT.offsetMin = new Vector2(0f, 0f);
                textAreaRT.offsetMax = new Vector2(-10f, 0f);
            }

            // Atualiza placeholder (tira o itálico padrão da Unity e aplica a cor certa)
            Transform placeholder = inputT.Find("Placeholder") != null ? inputT.Find("Placeholder") : inputT.Find("Text Area/Placeholder");
            if (placeholder != null)
            {
                TMP_Text ph = placeholder.GetComponent<TMP_Text>();
                if (ph != null)
                {
                    ph.text = "Informe seu nome de usuário ou e-mail";
                    ph.fontStyle = FontStyles.Normal;
                    ph.color = PlaceholderGray;
                }
            }

            // Texto digitado pelo usuário (mesma cor de placeholder, sem itálico)
            Transform textDigitado = inputT.Find("Text") != null ? inputT.Find("Text") : inputT.Find("Text Area/Text");
            if (textDigitado != null)
            {
                TMP_Text txt = textDigitado.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    txt.fontStyle = FontStyles.Normal;
                    txt.color = PlaceholderGray;
                }
            }

            // Desativa ícone dentro do campo, se existir
            // (na cena atual esse objeto se chama "Image", não "Icon")
            Transform icon = inputT.Find("Icon");
            if (icon == null) icon = inputT.Find("Image");
            if (icon != null) icon.gameObject.SetActive(false);
        }

        // ---------- 7. Label + dropdown de turma ----------
        Transform labelClassT = card.transform.Find("LabelClass");
        if (labelClassT != null)
        {
            TMP_Text lbl = labelClassT.GetComponent<TMP_Text>();
            lbl.text = "Turma";
            lbl.color = LabelGray;
            lbl.fontSize = 26;
            lbl.enableAutoSizing = false;
            lbl.overflowMode = TextOverflowModes.Overflow;
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchorsInsideCard(labelClassT.GetComponent<RectTransform>(), 64, 656, 476, 548);
        }

        Transform dropdownT = card.transform.Find("TurmaDropdown");
        if (dropdownT != null)
        {
            SetAnchorsInsideCard(dropdownT.GetComponent<RectTransform>(), 64, 656, 570, 649);
            Image dropImg = dropdownT.GetComponent<Image>();
            ApplySprite(dropImg, "input-rounded");

            // Mesmo ajuste de cor/estilo do texto "Digite uma opção" dentro do dropdown
            Transform dropLabel = dropdownT.Find("Label");
            if (dropLabel != null)
            {
                TMP_Text dropTxt = dropLabel.GetComponent<TMP_Text>();
                if (dropTxt != null)
                {
                    dropTxt.fontStyle = FontStyles.Normal;
                    dropTxt.color = PlaceholderGray;
                }

                // Mesma margem esquerda do input de usuário
                RectTransform dropLabelRT = dropLabel.GetComponent<RectTransform>();
                dropLabelRT.anchorMin = new Vector2(0.04f, dropLabelRT.anchorMin.y);
                dropLabelRT.offsetMin = new Vector2(0f, dropLabelRT.offsetMin.y);
            }

            // Bug do projeto original: a lista de opções ("Template") ficava ativa
            // por padrão, aparecendo duplicada abaixo do dropdown. Corrige aqui.
            Transform template = dropdownT.Find("Template");
            if (template != null)
            {
                template.gameObject.SetActive(false);

                // Estiliza a lista pra ficar parecida com a referência: card branco arredondado,
                // item selecionado com fundo azul claro, checkmark azul e maior, linhas mais altas
                Image templateImg = template.GetComponent<Image>();
                if (templateImg != null)
                {
                    ApplySprite(templateImg, "card-rounded");
                    templateImg.color = White;
                }

                // A Unity usa o objeto "Item" como molde: cada linha da lista, em tempo real,
                // nasce do tamanho/estilo dele. Deixa mais alto (linhas mais espaçosas).
                Transform item = FindDeepChild(template, "Item");
                if (item != null)
                {
                    RectTransform itemRT = item.GetComponent<RectTransform>();
                    itemRT.sizeDelta = new Vector2(itemRT.sizeDelta.x, 90f);
                }

                Transform itemBackground = FindDeepChild(template, "Item Background");
                if (itemBackground != null)
                {
                    Image ibImg = itemBackground.GetComponent<Image>();
                    if (ibImg != null) ibImg.color = BlueLight; // #E8F2FF, mesmo tom do fundo claro da tela
                }

                Transform itemCheckmark = FindDeepChild(template, "Item Checkmark");
                if (itemCheckmark != null)
                {
                    Image ckImg = itemCheckmark.GetComponent<Image>();
                    if (ckImg != null) ckImg.color = BlueStrong;

                    RectTransform ckRT = itemCheckmark.GetComponent<RectTransform>();
                    ckRT.sizeDelta = new Vector2(39f, 39f);
                    ckRT.anchoredPosition = new Vector2(66f, ckRT.anchoredPosition.y);
                }

                Transform itemLabel = FindDeepChild(template, "Item Label");
                if (itemLabel != null)
                {
                    TMP_Text itemTxt = itemLabel.GetComponent<TMP_Text>();
                    if (itemTxt != null)
                    {
                        itemTxt.color = TextDark;
                        itemTxt.fontStyle = FontStyles.Normal;
                        itemTxt.fontSize = 40;
                        itemTxt.enableAutoSizing = false;
                    }

                    // Mais espaço à esquerda (reservado pro checkmark maior) e à direita
                    RectTransform itemLabelRT = itemLabel.GetComponent<RectTransform>();
                    itemLabelRT.offsetMin = new Vector2(90f, itemLabelRT.offsetMin.y);
                    itemLabelRT.offsetMax = new Vector2(-16f, itemLabelRT.offsetMax.y);
                }

                // Gira a seta quando a lista abre/fecha.
                // Importante: a Unity NÃO reaproveita esse "Template" quando você clica no dropdown —
                // ela clona ele num objeto novo chamado "Dropdown List", direto dentro do Canvas.
                // Por isso o script observa o Canvas (procurando esse clone), não o Template.
                Transform arrow = dropdownT.Find("Arrow");
                if (arrow != null)
                {
                    DropdownArrowRotator rotator = dropdownT.GetComponent<DropdownArrowRotator>();
                    if (rotator == null) rotator = dropdownT.gameObject.AddComponent<DropdownArrowRotator>();

                    SerializedObject so = new SerializedObject(rotator);
                    so.FindProperty("arrow").objectReferenceValue = arrow.GetComponent<RectTransform>();
                    so.FindProperty("canvasRoot").objectReferenceValue = canvas;
                    so.ApplyModifiedProperties();
                }
            }
        }

        // ---------- 8. Botão Entrar ----------
        // Estado padrão (antes de preencher os campos): mesma cor forte #388AF8, só que
        // com ~30% de opacidade. Vira 100% opaco em tempo real (LoginManager.cs) quando o
        // usuário preenche o nome/e-mail e escolhe uma turma.
        Transform loginBtnT = card.transform.Find("LoginButton");
        if (loginBtnT != null)
        {
            SetAnchorsInsideCard(loginBtnT.GetComponent<RectTransform>(), 64, 656, 690, 785);
            Image btnImg = loginBtnT.GetComponent<Image>();
            ApplySprite(btnImg, "button-pill-filled");
            Color corBotaoEntrar = BlueStrong;
            corBotaoEntrar.a = 0.3f; // estado inicial: claro/inativo
            btnImg.color = corBotaoEntrar;

            TMP_Text btnTxt = loginBtnT.GetComponentInChildren<TMP_Text>();
            if (btnTxt != null)
            {
                btnTxt.text = "Entrar";
                btnTxt.color = White;
                btnTxt.fontStyle = FontStyles.Bold;
            }
        }

        // ---------- 9. Link "Esqueceu seu nome de usuário? Recupere aqui" ----------
        GameObject esqueceuRow = GetOrCreate(card.transform, "EsqueceuRow", typeof(HorizontalLayoutGroup));
        SetAnchorsInsideCard(esqueceuRow.GetComponent<RectTransform>(), 64, 656, 824, 847);
        HorizontalLayoutGroup hlg = esqueceuRow.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 6;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;

        GameObject esqueceuLabel = GetOrCreate(esqueceuRow.transform, "EsqueceuLabel", typeof(TextMeshProUGUI));
        TMP_Text esqTxt = esqueceuLabel.GetComponent<TMP_Text>();
        esqTxt.text = "Esqueceu seu nome de usuário?";
        esqTxt.color = TextGray;
        esqTxt.fontSize = 33;
        esqTxt.enableAutoSizing = false;

        GameObject recupereBtn = GetOrCreate(esqueceuRow.transform, "RecupereAquiButton", typeof(Button), typeof(TextMeshProUGUI));
        Image recImg = recupereBtn.GetComponent<Image>();
        if (recImg != null) recImg.color = new Color(0, 0, 0, 0); // transparente
        TMP_Text recTxt = recupereBtn.GetComponent<TMP_Text>();
        recTxt.text = "Recupere aqui";
        recTxt.color = BlueStrong;
        recTxt.fontStyle = FontStyles.Underline;
        recTxt.fontSize = 33;
        // OnClick não é conectado aqui de propósito — funcionalidade fica pra depois

        // ---------- 10. Divisor "ou" (sem linhas, só o texto) ----------
        GameObject divRow = GetOrCreate(card.transform, "DivisorOu", typeof(HorizontalLayoutGroup));
        SetAnchorsInsideCard(divRow.GetComponent<RectTransform>(), 64, 656, 883, 908);
        HorizontalLayoutGroup dlg = divRow.GetComponent<HorizontalLayoutGroup>();
        dlg.childAlignment = TextAnchor.MiddleCenter;
        dlg.spacing = 12;
        dlg.childForceExpandWidth = false;
        dlg.childForceExpandHeight = false;
        dlg.childControlWidth = true;
        dlg.childControlHeight = true;

        // Linhas antigas dos lados do "ou" — desativa se existirem de uma execução anterior
        Transform linhaEsqOld = divRow.transform.Find("LinhaEsquerda");
        if (linhaEsqOld != null) linhaEsqOld.gameObject.SetActive(false);
        Transform linhaDirOld = divRow.transform.Find("LinhaDireita");
        if (linhaDirOld != null) linhaDirOld.gameObject.SetActive(false);

        GameObject textoOu = GetOrCreate(divRow.transform, "TextoOu", typeof(TextMeshProUGUI));
        TMP_Text ouTxt = textoOu.GetComponent<TMP_Text>();
        ouTxt.text = "ou";
        ouTxt.color = TextGray;
        ouTxt.fontSize = 30;

        // ---------- 11. Botão "Entre como Professor (a)" ----------
        Transform profBtnT = card.transform.Find("BotaoProfessor");
        if (profBtnT != null)
        {
            SetAnchorsInsideCard(profBtnT.GetComponent<RectTransform>(), 64, 656, 958, 1053);
            Image profImg = profBtnT.GetComponent<Image>();

            // Remove o componente Outline antigo, se existir de uma execução anterior
            Outline outlineAntigo = profBtnT.GetComponent<Outline>();
            if (outlineAntigo != null) Object.DestroyImmediate(outlineAntigo);

            // Remove o preenchimento em camada extra de uma execução anterior (não é mais necessário)
            Transform fillAntigo = profBtnT.Find("ProfessorFill");
            if (fillAntigo != null) Object.DestroyImmediate(fillAntigo.gameObject);

            // Usa a imagem pronta com a borda já desenhada — sem tingir, ela já vem com a cor certa
            profImg.type = Image.Type.Simple;
            profImg.preserveAspect = false;
            profImg.color = White;
            ApplySprite(profImg, "button-pill-outline");
            profImg.type = Image.Type.Simple; // ApplySprite força Sliced por padrão; aqui queremos Simple

            TMP_Text profTxt = profBtnT.GetComponentInChildren<TMP_Text>();
            if (profTxt != null)
            {
                profTxt.text = "Entre como Professor (a)";
                profTxt.color = BlueStrong;
                profTxt.fontStyle = FontStyles.Bold;
            }
        }

        // ---------- 12. Rodapé (fora do card) ----------
        GameObject versaoText = GetOrCreate(canvas, "VersaoText", typeof(TextMeshProUGUI));
        RectTransform versaoRT = versaoText.GetComponent<RectTransform>();
        SetAnchors(versaoRT, 0f, 0f, 1f, 0f);
        versaoRT.pivot = new Vector2(0.5f, 0f);
        versaoRT.anchoredPosition = new Vector2(0, 84);
        versaoRT.sizeDelta = new Vector2(0, 30);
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
        direitosRT.anchoredPosition = new Vector2(0, 51);
        direitosRT.sizeDelta = new Vector2(0, 30);
        TMP_Text direitosTxt = direitosText.GetComponent<TMP_Text>();
        direitosTxt.text = "Todos os direitos reservados. RE4AI-AR©";
        direitosTxt.color = TextGray;
        direitosTxt.fontSize = 24;
        direitosTxt.alignment = TextAlignmentOptions.Center;

        // ---------- 13. Aplica a fonte Instrument Sans em TODOS os textos da tela ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos)
            {
                t.font = instrumentSans;
            }
        }

        EditorUtility.SetDirty(canvasGO);
        Debug.Log("LoginScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
    }

    // ---------- Helpers ----------

    // Busca recursiva (Transform.Find só olha filhos diretos, esse aqui vasculha todos os níveis)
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

    // Converte coordenadas medidas na imagem de referência (720x1560, origem no topo)
    // pra anchors relativos ao Card (que também está nessas mesmas proporções).
    private static void SetAnchorsInsideCard(RectTransform rt, float ximgLeft, float ximgRight, float yimgTop, float yimgBottom)
    {
        const float cardLeftImg = 32f, cardRightImg = 688f;
        const float cardTopImg = 96f, cardBottomImg = 1094f;
        float cardW = cardRightImg - cardLeftImg;
        float cardH = cardBottomImg - cardTopImg;

        float minX = (ximgLeft - cardLeftImg) / cardW;
        float maxX = (ximgRight - cardLeftImg) / cardW;
        float maxY = 1f - (yimgTop - cardTopImg) / cardH;
        float minY = 1f - (yimgBottom - cardTopImg) / cardH;

        rt.anchorMin = new Vector2(minX, minY);
        rt.anchorMax = new Vector2(maxX, maxY);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Retorna true se encontrou e aplicou o sprite; false se o arquivo não existe
    private static bool ApplySprite(Image img, string fileName)
    {
        string path = IconsPath + fileName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) return false;

        // Garante que a borda 9-slice esteja configurada — sem isso, "Sliced" não
        // preserva os cantos arredondados quando o objeto é esticado/comprimido
        // (era esse o motivo dos cantos quadrados na lista de turmas, por exemplo).
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.spriteBorder == Vector4.zero)
        {
            float w = sprite.rect.width;
            float h = sprite.rect.height;
            float borderSize = Mathf.Min(w, h) * 0.4f; // cobre bem o raio do canto arredondado
            importer.spriteBorder = new Vector4(borderSize, borderSize, borderSize, borderSize);
            importer.SaveAndReimport();
        }

        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        return true;
    }

    // Procura primeiro por um TMP Font Asset "Instrument...Regular"; se não achar, cai pra qualquer "Instrument"
    private static TMP_FontAsset LoadInstrumentSansFont()
    {
        string[] guidsRegular = AssetDatabase.FindAssets("Instrument Regular t:TMP_FontAsset");
        if (guidsRegular.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guidsRegular[0]));

        string[] guids = AssetDatabase.FindAssets("Instrument t:TMP_FontAsset");
        if (guids.Length == 0) return null;

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
    }
}