using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class MissionSceneBuilder
{
    private static readonly Color BlueStrong      = new Color32(0x38, 0x8A, 0xF8, 0xFF); // #388AF8
    private static readonly Color BlueLight       = new Color32(0xE8, 0xF2, 0xFF, 0xFF); // #E8F2FF
    private static readonly Color BlueTabActive   = new Color32(0x7A, 0xB4, 0xF8, 0xFF); // #7AB4F8
    private static readonly Color White           = Color.white;
    private static readonly Color TextDark        = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray        = new Color32(0x6B, 0x72, 0x80, 0xFF);
    private static readonly Color SearchBarGray   = new Color32(0xF3, 0xF5, 0xF7, 0xFF);
    private static readonly Color EmBreveBg       = new Color32(0xFC, 0xDD, 0xDD, 0xFF); // #FCDDDD
    private static readonly Color EmBreveIcon     = new Color32(0xEF, 0x44, 0x44, 0xFF); // #EF4444
    private static readonly Color ConcluidoBg     = new Color32(0xD6, 0xF4, 0xDE, 0xFF); // #D6F4DE
    private static readonly Color ConcluidoIcon   = new Color32(0x34, 0xC7, 0x59, 0xFF); // #34C759

    private const string IconsPath = "Assets/UI/Icons/";
    private const float CardTopImg = 212f, CardBottomImg = 1330f, ScreenH = 1560f, ScreenW = 720f;

    [MenuItem("Tools/Mission Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a MissionScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        // ---------- 1. Fundos ----------
        GameObject bgLight = GetOrCreate(canvas, "BackgroundLight", typeof(Image));
        bgLight.transform.SetSiblingIndex(0);
        Stretch(bgLight.GetComponent<RectTransform>());
        bgLight.GetComponent<Image>().color = BlueLight;

        // Mesmo item curvo usado na LoginScene (background-top.png), ancorado no topo,
        // com a altura calculada pela proporção real do PNG (não estica/achata)
        GameObject bg = GetOrCreate(canvas, "Background", typeof(Image));
        bg.transform.SetSiblingIndex(1);
        RectTransform bgRT = bg.GetComponent<RectTransform>();
        Image bgImg = bg.GetComponent<Image>();
        bool temImagemCurva = ApplySprite(bgImg, "background-top");

        if (!temImagemCurva)
        {
            // Fallback: se a imagem ainda não foi importada, retângulo liso só no topo
            SetAnchors(bgRT, 0f, 1f - CardTopImg / ScreenH, 1f, 1f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            bgImg.color = BlueStrong;
        }
        else
        {
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = false;
            bgImg.color = White; // não tinge — mantém a cor própria do PNG

            bgRT.anchorMin = new Vector2(0f, 1f);
            bgRT.anchorMax = new Vector2(1f, 1f);
            bgRT.pivot = new Vector2(0.5f, 1f);

            float aspect = bgImg.sprite.rect.height / bgImg.sprite.rect.width;
            float alturaNaTela = 900f * aspect; // mesma largura de referência usada no login
            bgRT.sizeDelta = new Vector2(0f, alturaNaTela);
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

        string[] paraDentroDoCard = { "TitleText", "MissionsScrollView" };
        foreach (string nome in paraDentroDoCard)
        {
            Transform t = canvas.Find(nome);
            if (t != null) t.SetParent(card.transform, true);
        }

        // ---------- 3. Cabeçalho: avatar, saudação e Sair ----------
        // Tamanho FIXO e quadrado (não depende de duas bordas de âncora, que podem
        // "desquadrar" se a proporção da tela mudar) — assim nunca fica oval/esticado.
        GameObject avatar = GetOrCreate(canvas, "Avatar", typeof(Image));
        avatar.transform.SetSiblingIndex(3);
        RectTransform avatarRT = avatar.GetComponent<RectTransform>();
        avatarRT.anchorMin = new Vector2(0f, 1f);
        avatarRT.anchorMax = new Vector2(0f, 1f);
        avatarRT.pivot = new Vector2(0f, 1f);
        avatarRT.sizeDelta = new Vector2(121f, 125.2f);
        avatarRT.anchoredPosition = new Vector2(64f, -89f);
        Image avatarImg = avatar.GetComponent<Image>();
        avatarImg.preserveAspect = true;
        ApplySprite(avatarImg, "avatar-aluno");
        avatarImg.type = Image.Type.Simple;

        Transform playerNameT = canvas.Find("PlayerNameText");
        if (playerNameT != null)
        {
            playerNameT.SetSiblingIndex(4);
            TMP_Text nameTxt = playerNameT.GetComponent<TMP_Text>();
            nameTxt.color = White;
            nameTxt.fontSize = 32;
            nameTxt.enableWordWrapping = false;
            nameTxt.alignment = TextAlignmentOptions.TopLeft;
            SetAnchorsFromImg(playerNameT.GetComponent<RectTransform>(), 165, 600, 60, 190);
            // "Olá," pequeno em cima, nome em negrito embaixo — via rich text no próprio texto
            // (o conteúdo real é montado no MissionsManager.cs com o nome vindo do Firebase)
        }

        Transform sairT = canvas.Find("BotaoSair");
        if (sairT != null)
        {
            sairT.SetSiblingIndex(5);
            SetAnchorsFromImg(sairT.GetComponent<RectTransform>(), 470, 640, 60, 104);

            // O BotaoSair TEM sua própria Image (é o fundo/área clicável do botão inteiro) —
            // isso que estava aparecendo como o "bloco branco". Deixa transparente.
            Image sairFundoImg = sairT.GetComponent<Image>();
            if (sairFundoImg != null)
            {
                sairFundoImg.sprite = null;
                sairFundoImg.color = new Color(0, 0, 0, 0);
            }

            // Ícone e texto lado a lado, em vez de sobrepostos
            HorizontalLayoutGroup sairLayout = sairT.GetComponent<HorizontalLayoutGroup>();
            if (sairLayout == null) sairLayout = sairT.gameObject.AddComponent<HorizontalLayoutGroup>();
            sairLayout.childAlignment = TextAnchor.MiddleRight;
            sairLayout.spacing = 2;
            sairLayout.childControlWidth = true;
            sairLayout.childControlHeight = true;
            sairLayout.childForceExpandWidth = false;
            sairLayout.childForceExpandHeight = false;

            TMP_Text sairTxt = sairT.GetComponentInChildren<TMP_Text>();
            if (sairTxt != null)
            {
                sairTxt.text = "Sair";
                sairTxt.color = White;
                sairTxt.fontStyle = FontStyles.Bold;
                sairTxt.fontSize = 24;
                sairTxt.enableWordWrapping = false; // nunca deixa quebrar letra por letra
                sairTxt.overflowMode = TextOverflowModes.Overflow;
                LayoutElement txtLE = sairTxt.GetComponent<LayoutElement>();
                if (txtLE == null) txtLE = sairTxt.gameObject.AddComponent<LayoutElement>();
                txtLE.preferredWidth = 100f; // espaço de sobra garantido pra "Sair" não quebrar
                txtLE.minWidth = 100f;
            }

            Transform sairIconT = FindDeepChild(sairT, "Image");
            if (sairIconT != null)
            {
                sairIconT.SetSiblingIndex(0); // ícone ANTES do texto (esquerda), estava invertido
                Image sairIcon = sairIconT.GetComponent<Image>();
                sairIcon.sprite = null; // limpa qualquer sprite quebrado de antes
                ApplySprite(sairIcon, "icon-exit");
                sairIcon.color = White;
                LayoutElement iconLE = sairIconT.GetComponent<LayoutElement>();
                if (iconLE == null) iconLE = sairIconT.gameObject.AddComponent<LayoutElement>();
                iconLE.preferredWidth = 28f;
                iconLE.preferredHeight = 28f;
            }
        }

        // ---------- 4. Título "Todas as missões" + "Filtrar" ----------
        Transform titleT = card.transform.Find("TitleText");
        if (titleT != null)
        {
            TMP_Text titleTxt = titleT.GetComponent<TMP_Text>();
            titleTxt.text = "Todas as missões";
            titleTxt.color = TextDark;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.fontSize = 50;
            titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchorsInsideCard(titleT.GetComponent<RectTransform>(), 64, 400, 262, 306);
        }

        GameObject filtrar = GetOrCreate(card.transform, "FiltrarText", typeof(TextMeshProUGUI));
        RectTransform filtrarRT = filtrar.GetComponent<RectTransform>();
        SetAnchorsInsideCard(filtrarRT, 500, 656, 262, 306);
        TMP_Text filtrarTxt = filtrar.GetComponent<TMP_Text>();
        filtrarTxt.text = "Filtrar";
        filtrarTxt.color = TextGray;
        filtrarTxt.fontSize = 29;
        filtrarTxt.fontStyle = FontStyles.Bold;
        filtrarTxt.alignment = TextAlignmentOptions.MidlineRight;

        // ---------- 5. Barra de busca (agora funcional: TMP_InputField de verdade) ----------
        GameObject searchBar = GetOrCreate(card.transform, "SearchBar", typeof(Image));
        RectTransform searchRT = searchBar.GetComponent<RectTransform>();
        SetAnchorsInsideCard(searchRT, 64, 656, 330, 428);
        Image searchImg = searchBar.GetComponent<Image>();
        searchImg.color = SearchBarGray;
        ApplySprite(searchImg, "input-rounded");

        // Remove o "SearchPlaceholder" de uma versão anterior (antes de virar TMP_InputField
        // de verdade) — era isso que estava duplicando o texto
        Transform placeholderAntigo = searchBar.transform.Find("SearchPlaceholder");
        if (placeholderAntigo != null) Object.DestroyImmediate(placeholderAntigo.gameObject);

        GameObject searchIcon = GetOrCreate(searchBar.transform, "SearchIcon", typeof(Image));
        RectTransform searchIconRT = searchIcon.GetComponent<RectTransform>();
        searchIconRT.anchorMin = new Vector2(0f, 0.5f);
        searchIconRT.anchorMax = new Vector2(0f, 0.5f);
        searchIconRT.sizeDelta = new Vector2(42f, 42f);
        searchIconRT.anchoredPosition = new Vector2(36f, 0f);
        Image searchIconImg = searchIcon.GetComponent<Image>();
        ApplySprite(searchIconImg, "icon-search");
        searchIconImg.color = TextGray;

        // Área de texto com máscara (clipa o texto digitado se passar do tamanho da barra)
        GameObject searchTextArea = GetOrCreate(searchBar.transform, "TextArea", typeof(RectMask2D));
        RectTransform searchTextAreaRT = searchTextArea.GetComponent<RectTransform>();
        searchTextAreaRT.anchorMin = Vector2.zero;
        searchTextAreaRT.anchorMax = Vector2.one;
        searchTextAreaRT.offsetMin = new Vector2(80f, 0f);
        searchTextAreaRT.offsetMax = new Vector2(-20f, 0f);

        GameObject searchPlaceholder = GetOrCreate(searchTextArea.transform, "Placeholder", typeof(TextMeshProUGUI));
        RectTransform searchPhRT = searchPlaceholder.GetComponent<RectTransform>();
        Stretch(searchPhRT);
        TMP_Text searchPhTxt = searchPlaceholder.GetComponent<TMP_Text>();
        searchPhTxt.text = "Buscar uma missão";
        searchPhTxt.color = TextGray;
        searchPhTxt.fontStyle = FontStyles.Italic;
        searchPhTxt.fontSize = 30;
        searchPhTxt.alignment = TextAlignmentOptions.MidlineLeft;

        GameObject searchTextObj = GetOrCreate(searchTextArea.transform, "Text", typeof(TextMeshProUGUI));
        RectTransform searchTextRT = searchTextObj.GetComponent<RectTransform>();
        Stretch(searchTextRT);
        TMP_Text searchTextTxt = searchTextObj.GetComponent<TMP_Text>();
        searchTextTxt.color = TextDark;
        searchTextTxt.fontSize = 30;
        searchTextTxt.alignment = TextAlignmentOptions.MidlineLeft;

        TMP_InputField searchInput = searchBar.GetComponent<TMP_InputField>();
        if (searchInput == null) searchInput = searchBar.AddComponent<TMP_InputField>();
        searchInput.textViewport = searchTextAreaRT;
        searchInput.textComponent = searchTextTxt;
        searchInput.placeholder = searchPhTxt;
        searchInput.text = "";
        // Força o campo a "acordar" de verdade — construído por código, às vezes ele
        // não inicializa direito sem isso
        EditorUtility.SetDirty(searchInput);
        searchInput.enabled = false;
        searchInput.enabled = true;

        // ---------- 6. Cards de missão ----------
        // Garante que o VerticalLayoutGroup do Content realmente controle a altura de
        // cada card (senão o LayoutElement.preferredHeight que definimos abaixo não faz nada
        // e cada card fica "espremido" na altura antiga, cortando o conteúdo novo)
        Transform contentT = FindDeepChild(card.transform, "Content");
        if (contentT != null)
        {
            VerticalLayoutGroup vlg = contentT.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandHeight = false;
            }
        }

        // Só ficam 4 (a referência mostra 4); os 2 extras somem
        DesativarCard(card.transform, "Mission5Card");
        DesativarCard(card.transform, "Mission6Card");

        MontarCardMissao(card.transform, "Mission1Button", 1, "Model Needs",
            "Descrição breve da atividade e para que serve", "mission-icon-1", concluidoDeVerdade: true);
        MontarCardMissao(card.transform, "Mission2Card", 2, "Nome da missão",
            "Descrição breve da atividade e para que serve", "mission-icon-2", concluidoDeVerdade: false);
        MontarCardMissao(card.transform, "Mission3Card", 3, "Nome da missão",
            "Descrição breve da atividade e para que serve", "mission-icon-3", concluidoDeVerdade: false);
        MontarCardMissao(card.transform, "Mission4Card", 4, "Nome da missão",
            "Descrição breve da atividade e para que serve", "mission-icon-4", concluidoDeVerdade: false);

        // ---------- 7. Barra de navegação inferior ----------
        // Fundo azul escuro: 410 x 142, pos y 99
        GameObject navBar = GetOrCreate(canvas, "BottomNav", typeof(Image));
        RectTransform navRT = navBar.GetComponent<RectTransform>();
        navRT.anchorMin = new Vector2(0.5f, 0f);
        navRT.anchorMax = new Vector2(0.5f, 0f);
        navRT.pivot = new Vector2(0.5f, 0f);
        navRT.anchoredPosition = new Vector2(0f, 99f);
        navRT.sizeDelta = new Vector2(410f, 142f);
        Image navImg = navBar.GetComponent<Image>();
        navImg.color = White; // não tinge — a imagem já vem com a cor certa
        navImg.type = Image.Type.Simple;
        navImg.preserveAspect = false;
        ApplySprite(navImg, "nav-bar");

        // Destaque atrás de "Missões" (aba ativa): 187 x 112, pos x 18.5
        GameObject tabActiveBg = GetOrCreate(navBar.transform, "TabActiveBg", typeof(Image));
        RectTransform tabActiveRT = tabActiveBg.GetComponent<RectTransform>();
        tabActiveRT.anchorMin = new Vector2(0f, 0.5f);
        tabActiveRT.anchorMax = new Vector2(0f, 0.5f);
        tabActiveRT.pivot = new Vector2(0f, 0.5f);
        tabActiveRT.sizeDelta = new Vector2(187f, 112f);
        tabActiveRT.anchoredPosition = new Vector2(18.5f, 0f);
        Image tabActiveImg = tabActiveBg.GetComponent<Image>();
        tabActiveImg.color = White;
        tabActiveImg.type = Image.Type.Simple;
        ApplySprite(tabActiveImg, "tab-active-bg");

        // Ícone EM CIMA do texto "Missões" (empilhado, não lado a lado)
        GameObject tabMissoesConteudo = GetOrCreate(tabActiveBg.transform, "Conteudo", typeof(VerticalLayoutGroup));
        RectTransform tabMissoesRT = tabMissoesConteudo.GetComponent<RectTransform>();
        Stretch(tabMissoesRT);
        // Remove um HorizontalLayoutGroup de execução anterior, se existir
        HorizontalLayoutGroup missoesLayoutAntigo = tabMissoesConteudo.GetComponent<HorizontalLayoutGroup>();
        if (missoesLayoutAntigo != null) Object.DestroyImmediate(missoesLayoutAntigo);
        VerticalLayoutGroup missoesLayout = tabMissoesConteudo.GetComponent<VerticalLayoutGroup>();
        if (missoesLayout == null) missoesLayout = tabMissoesConteudo.AddComponent<VerticalLayoutGroup>();
        missoesLayout.childAlignment = TextAnchor.MiddleCenter;
        missoesLayout.spacing = 2;
        missoesLayout.childControlWidth = true;
        missoesLayout.childControlHeight = true;
        missoesLayout.childForceExpandWidth = false;
        missoesLayout.childForceExpandHeight = false;

        GameObject missoesIcone = GetOrCreate(tabMissoesConteudo.transform, "Icone", typeof(Image));
        Image missoesIconeImg = missoesIcone.GetComponent<Image>();
        ApplySprite(missoesIconeImg, "icon-flag");
        missoesIconeImg.color = White;
        LayoutElement missoesIconeLE = missoesIcone.GetComponent<LayoutElement>();
        if (missoesIconeLE == null) missoesIconeLE = missoesIcone.AddComponent<LayoutElement>();
        missoesIconeLE.preferredWidth = 28f;
        missoesIconeLE.preferredHeight = 28f;

        GameObject missoesTexto = GetOrCreate(tabMissoesConteudo.transform, "Texto", typeof(TextMeshProUGUI));
        TMP_Text missoesTxt = missoesTexto.GetComponent<TMP_Text>();
        missoesTxt.text = "Missões";
        missoesTxt.color = White;
        missoesTxt.fontStyle = FontStyles.Bold;
        missoesTxt.fontSize = 20;

        // O clique de "Ranking" precisa continuar funcionando — deixa o botão que já existe
        // do lado direito da barra, agora VISÍVEL, com ícone em cima do texto igual ao Missões
        Transform rankingT = FindDeepChild(canvas, "BotaoRanking");
        if (rankingT != null)
        {
            rankingT.SetParent(navBar.transform, true);
            RectTransform rankingRT = rankingT.GetComponent<RectTransform>();
            rankingRT.anchorMin = new Vector2(0.5f, 0f);
            rankingRT.anchorMax = new Vector2(1f, 1f);
            rankingRT.offsetMin = Vector2.zero;
            rankingRT.offsetMax = Vector2.zero;

            Image rankingImg = rankingT.GetComponent<Image>();
            if (rankingImg != null) rankingImg.color = new Color(0, 0, 0, 0); // fundo continua invisível

            HorizontalLayoutGroup rankingLayoutAntigo = rankingT.GetComponent<HorizontalLayoutGroup>();
            if (rankingLayoutAntigo != null) Object.DestroyImmediate(rankingLayoutAntigo);
            VerticalLayoutGroup rankingLayout = rankingT.GetComponent<VerticalLayoutGroup>();
            if (rankingLayout == null) rankingLayout = rankingT.gameObject.AddComponent<VerticalLayoutGroup>();
            rankingLayout.childAlignment = TextAnchor.MiddleCenter;
            rankingLayout.spacing = 2;
            rankingLayout.childControlWidth = true;
            rankingLayout.childControlHeight = true;
            rankingLayout.childForceExpandWidth = false;
            rankingLayout.childForceExpandHeight = false;

            Transform rankingIconeT = rankingT.Find("Icone");
            GameObject rankingIcone = rankingIconeT != null ? rankingIconeT.gameObject
                : GetOrCreate(rankingT, "Icone", typeof(Image));
            Image rankingIconeImg = rankingIcone.GetComponent<Image>();
            if (rankingIconeImg == null) rankingIconeImg = rankingIcone.AddComponent<Image>();
            ApplySprite(rankingIconeImg, "icon-rank");
            rankingIconeImg.color = White;
            LayoutElement rankingIconeLE = rankingIcone.GetComponent<LayoutElement>();
            if (rankingIconeLE == null) rankingIconeLE = rankingIcone.AddComponent<LayoutElement>();
            rankingIconeLE.preferredWidth = 28f;
            rankingIconeLE.preferredHeight = 28f;

            Transform rankingTextoT = rankingT.Find("Texto");
            GameObject rankingTexto = rankingTextoT != null ? rankingTextoT.gameObject
                : GetOrCreate(rankingT, "Texto", typeof(TextMeshProUGUI));
            TMP_Text rankingTxt = rankingTexto.GetComponent<TMP_Text>();
            if (rankingTxt == null) rankingTxt = rankingTexto.AddComponent<TextMeshProUGUI>();
            rankingTxt.text = "Ranking";
            rankingTxt.color = White;
            rankingTxt.fontStyle = FontStyles.Bold;
            rankingTxt.fontSize = 20;

            // Some com qualquer texto/ícone de versões antigas que não seja o que a gente
            // acabou de configurar (evita sobra tipo "Text (TMP)" original)
            foreach (Transform filho in rankingT)
            {
                if (filho == rankingIcone.transform || filho == rankingTexto.transform) continue;
                filho.gameObject.SetActive(false);
            }
        }

        // ---------- 7.5 Spinner de carregamento ----------
        GameObject spinner = GetOrCreate(card.transform, "LoadingSpinner", typeof(Image));
        RectTransform spinnerRT = spinner.GetComponent<RectTransform>();
        spinnerRT.anchorMin = new Vector2(0.5f, 0.5f);
        spinnerRT.anchorMax = new Vector2(0.5f, 0.5f);
        spinnerRT.sizeDelta = new Vector2(70f, 70f);
        spinnerRT.anchoredPosition = new Vector2(0f, -260f); // dentro da área da lista de missões
        Image spinnerImg = spinner.GetComponent<Image>();
        spinnerImg.color = BlueStrong;
        ApplySprite(spinnerImg, "icon-loading");
        SpinnerRotator rotator = spinner.GetComponent<SpinnerRotator>();
        if (rotator == null) spinner.AddComponent<SpinnerRotator>();
        spinner.SetActive(false); // MissionsManager.cs ativa/desativa em tempo real
        // ---------- Popup de confirmação de "Sair" — reconstrói do zero (limpa tudo
        // que já existia antes), igual fizemos na RankingScene ----------
        Transform popupSairT = canvas.Find("PopupConfirmacao");
        if (popupSairT != null)
        {
            popupSairT.SetAsLastSibling(); // sempre por cima de tudo
            RectTransform popupSairRT = popupSairT.GetComponent<RectTransform>();
            Stretch(popupSairRT);

            Image popupSairFundoImg = popupSairT.GetComponent<Image>();
            if (popupSairFundoImg == null) popupSairFundoImg = popupSairT.gameObject.AddComponent<Image>();
            popupSairFundoImg.sprite = null;
            popupSairFundoImg.color = new Color(0, 0, 0, 0.5f);

            // Limpa QUALQUER filho antigo direto do popup (Background, BotaoSim, BotaoNao,
            // TextConfirmacao originais) — vamos recriar tudo do zero, sem herdar sobra
            Transform popupCardAntigo = popupSairT.Find("Background");
            if (popupCardAntigo != null) Object.DestroyImmediate(popupCardAntigo.gameObject);
            Transform botaoSimAntigoRaiz = popupSairT.Find("BotaoSim");
            if (botaoSimAntigoRaiz != null) Object.DestroyImmediate(botaoSimAntigoRaiz.gameObject);
            Transform botaoNaoAntigoRaiz = popupSairT.Find("BotaoNao");
            if (botaoNaoAntigoRaiz != null) Object.DestroyImmediate(botaoNaoAntigoRaiz.gameObject);
            Transform textoAntigoRaiz = popupSairT.Find("TextConfirmacao");
            if (textoAntigoRaiz != null) Object.DestroyImmediate(textoAntigoRaiz.gameObject);

            // Card branco central
            GameObject popupCard = GetOrCreate(popupSairT, "Background", typeof(Image));
            RectTransform popupCardRT = popupCard.GetComponent<RectTransform>();
            popupCardRT.anchorMin = new Vector2(0.5f, 0.5f);
            popupCardRT.anchorMax = new Vector2(0.5f, 0.5f);
            popupCardRT.pivot = new Vector2(0.5f, 0.5f);
            popupCardRT.sizeDelta = new Vector2(600f, 420f);
            popupCardRT.anchoredPosition = Vector2.zero;
            Image popupCardImg = popupCard.GetComponent<Image>();
            popupCardImg.color = White;
            ApplySprite(popupCardImg, "card-rounded");

            // Título "Sair"
            GameObject tituloSair = GetOrCreate(popupCard.transform, "TituloSair", typeof(TextMeshProUGUI));
            RectTransform tituloSairRT = tituloSair.GetComponent<RectTransform>();
            tituloSairRT.anchorMin = new Vector2(0f, 1f);
            tituloSairRT.anchorMax = new Vector2(1f, 1f);
            tituloSairRT.pivot = new Vector2(0.5f, 1f);
            tituloSairRT.sizeDelta = new Vector2(0f, 50f);
            tituloSairRT.anchoredPosition = new Vector2(0f, -32f);
            tituloSairRT.offsetMin = new Vector2(32f, tituloSairRT.offsetMin.y);
            tituloSairRT.offsetMax = new Vector2(-32f, tituloSairRT.offsetMax.y);
            TMP_Text tituloSairTxt = tituloSair.GetComponent<TMP_Text>();
            tituloSairTxt.text = "Sair";
            tituloSairTxt.color = TextDark;
            tituloSairTxt.fontStyle = FontStyles.Bold;
            tituloSairTxt.fontSize = 34;
            tituloSairTxt.alignment = TextAlignmentOptions.TopLeft;

            // Texto explicativo
            GameObject textoSair = GetOrCreate(popupCard.transform, "TextConfirmacao", typeof(TextMeshProUGUI));
            RectTransform textoSairRT = textoSair.GetComponent<RectTransform>();
            textoSairRT.anchorMin = new Vector2(0f, 1f);
            textoSairRT.anchorMax = new Vector2(1f, 1f);
            textoSairRT.pivot = new Vector2(0.5f, 1f);
            textoSairRT.sizeDelta = new Vector2(0f, 90f);
            textoSairRT.anchoredPosition = new Vector2(0f, -96f);
            textoSairRT.offsetMin = new Vector2(32f, textoSairRT.offsetMin.y);
            textoSairRT.offsetMax = new Vector2(-32f, textoSairRT.offsetMax.y);
            TMP_Text textoSairTxt = textoSair.GetComponent<TMP_Text>();
            textoSairTxt.text = "Você será desconectado deste dispositivo e seu progresso será salvo. Deseja continuar?";
            textoSairTxt.color = TextGray;
            textoSairTxt.fontSize = 24;
            textoSairTxt.alignment = TextAlignmentOptions.TopLeft;
            textoSairTxt.enableWordWrapping = true;

            // Botão vermelho "Sim, sair agora" — criado do zero
            GameObject botaoSim = GetOrCreate(popupCard.transform, "BotaoSim", typeof(Button), typeof(Image));
            RectTransform botaoSimRT = botaoSim.GetComponent<RectTransform>();
            botaoSimRT.anchorMin = new Vector2(0.5f, 0f);
            botaoSimRT.anchorMax = new Vector2(0.5f, 0f);
            botaoSimRT.pivot = new Vector2(0.5f, 0f);
            botaoSimRT.sizeDelta = new Vector2(536f, 84f);
            botaoSimRT.anchoredPosition = new Vector2(0f, 108f);
            Image botaoSimImg = botaoSim.GetComponent<Image>();
            bool temFundoVermelho = ApplySprite(botaoSimImg, "popup-btn-red");
            if (temFundoVermelho) { botaoSimImg.color = White; botaoSimImg.type = Image.Type.Simple; }
            else
            {
                botaoSimImg.color = new Color32(0xEF, 0x44, 0x44, 0xFF); // vermelho (fallback)
                ApplySprite(botaoSimImg, "button-pill-filled");
            }
            GameObject botaoSimTextoGO = GetOrCreate(botaoSim.transform, "Texto", typeof(TextMeshProUGUI));
            TMP_Text botaoSimTxt = botaoSimTextoGO.GetComponent<TMP_Text>();
            Stretch(botaoSimTxt.GetComponent<RectTransform>());
            botaoSimTxt.text = "Sim, sair agora";
            botaoSimTxt.color = White;
            botaoSimTxt.fontStyle = FontStyles.Bold;
            botaoSimTxt.fontSize = 28;
            botaoSimTxt.alignment = TextAlignmentOptions.Center;

            // Botão claro "Voltar para o app" — criado do zero
            GameObject botaoNao = GetOrCreate(popupCard.transform, "BotaoNao", typeof(Button), typeof(Image));
            RectTransform botaoNaoRT = botaoNao.GetComponent<RectTransform>();
            botaoNaoRT.anchorMin = new Vector2(0.5f, 0f);
            botaoNaoRT.anchorMax = new Vector2(0.5f, 0f);
            botaoNaoRT.pivot = new Vector2(0.5f, 0f);
            botaoNaoRT.sizeDelta = new Vector2(536f, 84f);
            botaoNaoRT.anchoredPosition = new Vector2(0f, 20f);
            Image botaoNaoImg = botaoNao.GetComponent<Image>();
            bool temFundoBranco = ApplySprite(botaoNaoImg, "popup-btn-white");
            if (temFundoBranco) { botaoNaoImg.color = White; botaoNaoImg.type = Image.Type.Simple; }
            else
            {
                botaoNaoImg.color = White; // fallback
                ApplySprite(botaoNaoImg, "button-pill-filled");
            }
            GameObject botaoNaoTextoGO = GetOrCreate(botaoNao.transform, "Texto", typeof(TextMeshProUGUI));
            TMP_Text botaoNaoTxt = botaoNaoTextoGO.GetComponent<TMP_Text>();
            Stretch(botaoNaoTxt.GetComponent<RectTransform>());
            botaoNaoTxt.text = "Voltar para o app";
            botaoNaoTxt.color = TextDark;
            botaoNaoTxt.fontStyle = FontStyles.Bold;
            botaoNaoTxt.fontSize = 26;
            botaoNaoTxt.alignment = TextAlignmentOptions.Center;

            popupSairT.gameObject.SetActive(false); // MissionsManager.cs controla quando aparece
        }


        // ---------- 8. Aplica a fonte Instrument Sans em tudo ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        // ---------- 9. Posiciona o ScrollView de verdade (a causa real do "corte" era ele
        // ainda estar na posição antiga, sobrepondo a barra de busca e cobrindo o topo do 1º card) ----------
        Transform scrollT = FindDeepChild(card.transform, "MissionsScrollView");
        if (scrollT == null) scrollT = card.transform.Find("MissionsScrollView");
        if (scrollT != null)
        {
            SetAnchorsInsideCard(scrollT.GetComponent<RectTransform>(), 32, 688, 440, CardBottomImg - 20);

            ScrollRect scrollRect = scrollT.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f; // 1 = topo, 0 = fim
                scrollRect.movementType = ScrollRect.MovementType.Elastic; // scroll normal de volta
            }
        }

        // Conecta os campos novos do MissionsManager.cs automaticamente (busca, spinner,
        // lista de missões) — não precisa arrastar nada no Inspector
        MissionsManager missionsManager = canvasGO.GetComponentInChildren<MissionsManager>(true);
        if (missionsManager != null && contentT != null)
        {
            SerializedObject so = new SerializedObject(missionsManager);
            SerializedProperty searchProp = so.FindProperty("searchInputField");
            if (searchProp != null) searchProp.objectReferenceValue = searchInput;
            SerializedProperty contentProp = so.FindProperty("missionsContent");
            if (contentProp != null) contentProp.objectReferenceValue = contentT;
            SerializedProperty spinnerProp = so.FindProperty("loadingSpinner");
            if (spinnerProp != null) spinnerProp.objectReferenceValue = spinner;
            so.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGO.GetComponent<RectTransform>());

        // Reforça de novo DEPOIS do rebuild de layout (o ForceRebuildLayoutImmediate às vezes
        // recalcula a posição do scroll e desfaz o que setamos acima)
        if (scrollT != null)
        {
            ScrollRect scrollRect2 = scrollT.GetComponent<ScrollRect>();
            if (scrollRect2 != null) scrollRect2.verticalNormalizedPosition = 1f;
        }

        Debug.Log("MissionScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
    }

    // ---------- Monta um card de missão inteiro ----------
    private static void MontarCardMissao(Transform cardPai, string nomeObjeto, int numero, string nomeMissao,
        string descricao, string nomeIconeMissao, bool concluidoDeVerdade)
    {
        Transform missaoT = FindDeepChild(cardPai, nomeObjeto);
        if (missaoT == null) return;

        missaoT.gameObject.SetActive(true);

        // Limpa qualquer conteúdo antigo (texto/imagem) que já existia direto no card,
        // pra não ficar sobreposto/misturado com a nova estrutura (ícone + coluna de texto)
        Image cardBaseImg = missaoT.GetComponent<Image>();
        if (cardBaseImg != null)
        {
            cardBaseImg.sprite = null;
            cardBaseImg.color = White;
        }
        foreach (Transform filhoAntigo in missaoT)
        {
            bool ehNovo = filhoAntigo.name == "IconBox" || filhoAntigo.name == "TextColumn"
                || filhoAntigo.name == "Image"
                || filhoAntigo.name == "Mission1CompletedBadge" || filhoAntigo.name == "EmBreveBadge";
            if (!ehNovo) filhoAntigo.gameObject.SetActive(false);
        }

        LayoutElement le = missaoT.GetComponent<LayoutElement>();
        if (le == null) le = missaoT.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 280f;
        le.minHeight = 280f;

        // Ícone da missão — imagem direta, sem caixinha de fundo (igual fizemos no
        // troféu da ResultScene: a caixa deformava a imagem)
        Transform iconBoxAntigo = missaoT.Find("IconBox");
        if (iconBoxAntigo != null) Object.DestroyImmediate(iconBoxAntigo.gameObject);

        // Sobra da versão anterior (usava "Icon" antes de virar "Image") — só desativa
        Transform iconAntigo = missaoT.Find("Icon");
        if (iconAntigo != null) iconAntigo.gameObject.SetActive(false);

        GameObject iconImg = GetOrCreate(missaoT, "Image", typeof(Image));
        iconImg.SetActive(true);
        RectTransform iconImgRT = iconImg.GetComponent<RectTransform>();
        iconImgRT.anchorMin = new Vector2(0f, 0.5f);
        iconImgRT.anchorMax = new Vector2(0f, 0.5f);
        iconImgRT.pivot = new Vector2(0f, 0.5f);
        iconImgRT.sizeDelta = new Vector2(240f, 240f); // mesma posição/tamanho que a IconBox ocupava
        iconImgRT.anchoredPosition = new Vector2(35f, 46f);
        Image iconImgImg = iconImg.GetComponent<Image>();
        iconImgImg.preserveAspect = true;
        ApplySprite(iconImgImg, nomeIconeMissao);

        // Coluna de texto (label "Missão N", nome em negrito, descrição)
        // A margem "Left 272 / Right -272" que você mediu ficou concentrada aqui, no
        // container — os três textos dentro dele ficam esticados 100% da largura dele,
        // assim não precisa repetir a margem em cada um (mais fácil de manter).
        GameObject textCol = GetOrCreate(missaoT, "TextColumn", typeof(RectTransform));
        RectTransform textColRT = textCol.GetComponent<RectTransform>();
        textColRT.anchorMin = new Vector2(0f, 0f);
        textColRT.anchorMax = new Vector2(1f, 1f);
        textColRT.offsetMin = new Vector2(330f, 10f);
        textColRT.offsetMax = new Vector2(-32f, -10f);

        GameObject missaoLabel = GetOrCreate(textCol.transform, "MissaoLabel", typeof(TextMeshProUGUI));
        RectTransform missaoLabelRT = missaoLabel.GetComponent<RectTransform>();
        missaoLabelRT.anchorMin = new Vector2(0f, 1f);
        missaoLabelRT.anchorMax = new Vector2(1f, 1f);
        missaoLabelRT.pivot = new Vector2(0f, 1f);
        missaoLabelRT.anchoredPosition = Vector2.zero;
        missaoLabelRT.offsetMin = new Vector2(0f, missaoLabelRT.offsetMin.y);
        missaoLabelRT.offsetMax = new Vector2(0f, missaoLabelRT.offsetMax.y);
        missaoLabelRT.sizeDelta = new Vector2(0f, 36f);
        TMP_Text missaoLabelTxt = missaoLabel.GetComponent<TMP_Text>();
        missaoLabelTxt.text = "Missão " + numero;
        missaoLabelTxt.color = TextGray;
        missaoLabelTxt.fontSize = 26;
        missaoLabelTxt.alignment = TextAlignmentOptions.TopLeft;

        GameObject nomeMissaoObj = GetOrCreate(textCol.transform, "NomeMissao", typeof(TextMeshProUGUI));
        RectTransform nomeRT = nomeMissaoObj.GetComponent<RectTransform>();
        nomeRT.anchorMin = new Vector2(0f, 1f);
        nomeRT.anchorMax = new Vector2(1f, 1f);
        nomeRT.pivot = new Vector2(0f, 1f);
        nomeRT.anchoredPosition = new Vector2(0f, -40f);
        nomeRT.offsetMin = new Vector2(0f, nomeRT.offsetMin.y);
        nomeRT.offsetMax = new Vector2(0f, nomeRT.offsetMax.y);
        nomeRT.sizeDelta = new Vector2(0f, 44f);
        TMP_Text nomeTxt = nomeMissaoObj.GetComponent<TMP_Text>();
        nomeTxt.text = nomeMissao;
        nomeTxt.color = TextDark;
        nomeTxt.fontStyle = FontStyles.Bold;
        nomeTxt.fontSize = 36;
        nomeTxt.alignment = TextAlignmentOptions.TopLeft;

        GameObject descObj = GetOrCreate(textCol.transform, "Descricao", typeof(TextMeshProUGUI));
        RectTransform descRT = descObj.GetComponent<RectTransform>();
        descRT.anchorMin = new Vector2(0f, 1f);
        descRT.anchorMax = new Vector2(1f, 1f);
        descRT.pivot = new Vector2(0f, 1f);
        descRT.anchoredPosition = new Vector2(0f, -92f);
        descRT.offsetMin = new Vector2(0f, descRT.offsetMin.y);
        descRT.offsetMax = new Vector2(0f, descRT.offsetMax.y);
        descRT.sizeDelta = new Vector2(0f, 80f);
        TMP_Text descTxt = descObj.GetComponent<TMP_Text>();
        descTxt.text = descricao;
        descTxt.color = TextGray;
        descTxt.fontSize = 28;
        descTxt.alignment = TextAlignmentOptions.TopLeft;
        descTxt.enableWordWrapping = true;

        // Badge: "Concluído" pra missão 1 (controlado em tempo real pelo MissionsManager.cs),
        // "Em breve" fixo pras outras (ainda não implementadas)
        if (concluidoDeVerdade)
        {
            Transform badge = FindDeepChild(missaoT, "Mission1CompletedBadge");
            if (badge != null)
            {
                MontarBadge(badge, textCol.transform, "Concluído", ConcluidoBg, ConcluidoIcon, "icon-check",
                    "badge-concluido-bg", 185.4f, 55.2f);
                DeixarSoUm(missaoT, "Mission1CompletedBadge", badge);
            }
        }
        else
        {
            Transform badgeExistente = FindDeepChild(missaoT, "EmBreveBadge");
            GameObject badgeGO = badgeExistente != null ? badgeExistente.gameObject
                : GetOrCreate(missaoT, "EmBreveBadge", typeof(Image));
            MontarBadge(badgeGO.transform, textCol.transform, "Em breve", EmBreveBg, EmBreveIcon, "icon-lock",
                "badge-embreve-bg", 185.4f, 55.2f);
            DeixarSoUm(missaoT, "EmBreveBadge", badgeGO.transform);
        }
    }

    private static void MontarBadge(Transform badge, Transform textColuna, string texto, Color corFundo, Color corIcone,
        string nomeIcone, string nomeSpriteFundo, float larguraFixa, float alturaFixa)
    {
        bool temTamanhoFixo = larguraFixa > 0 && alturaFixa > 0;

        badge.SetParent(textColuna, true);
        RectTransform badgeRT = badge.GetComponent<RectTransform>();
        badgeRT.anchorMin = new Vector2(1f, 1f);
        badgeRT.anchorMax = new Vector2(1f, 1f);
        badgeRT.pivot = new Vector2(1f, 1f);
        badgeRT.anchoredPosition = temTamanhoFixo ? new Vector2(-24f, 8f) : Vector2.zero;
        badgeRT.sizeDelta = temTamanhoFixo ? new Vector2(larguraFixa, alturaFixa) : new Vector2(0f, 36f);
        if (!temTamanhoFixo)
        {
            badgeRT.anchorMin = new Vector2(0.65f, 1f);
        }

        Image badgeImg = badge.GetComponent<Image>();
        if (badgeImg == null) badgeImg = badge.gameObject.AddComponent<Image>();
        badgeImg.color = temTamanhoFixo ? White : corFundo; // se tem sprite dedicado, não tinge (já vem com a cor)
        if (!(temTamanhoFixo && ApplySprite(badgeImg, nomeSpriteFundo)))
            ApplySprite(badgeImg, "button-pill-filled");
        if (temTamanhoFixo) { badgeImg.color = White; badgeImg.type = Image.Type.Simple; }

        HorizontalLayoutGroup hlg = badge.GetComponent<HorizontalLayoutGroup>();
        if (hlg == null) hlg = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = temTamanhoFixo ? new RectOffset(14, 14, 4, 4) : new RectOffset(12, 12, 4, 4);
        hlg.spacing = temTamanhoFixo ? 8 : 6;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        // No badge de tamanho fixo, o layout NÃO controla o tamanho dos filhos (só a posição) —
        // assim o ícone do cadeado pode ficar do tamanho que a gente quiser, sem ser espremido.
        hlg.childControlWidth = !temTamanhoFixo;
        hlg.childControlHeight = !temTamanhoFixo;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject icone = GetOrCreate(badge, "BadgeIcon", typeof(Image));
        Image iconeImg = icone.GetComponent<Image>();
        ApplySprite(iconeImg, nomeIcone);
        iconeImg.color = corIcone;

        if (temTamanhoFixo)
        {
            // Tamanho manual direto no RectTransform (o layout está com controlWidth/Height
            // desligado pra esse badge, então esse valor não vai ser sobrescrito)
            RectTransform iconeRT = icone.GetComponent<RectTransform>();
            iconeRT.sizeDelta = new Vector2(30f, 30f);
        }
        else
        {
            LayoutElement iconeLE = icone.GetComponent<LayoutElement>();
            if (iconeLE == null) iconeLE = icone.AddComponent<LayoutElement>();
            iconeLE.preferredWidth = 22f;
            iconeLE.preferredHeight = 22f;
        }

        GameObject txt = GetOrCreate(badge, "BadgeText", typeof(TextMeshProUGUI));
        TMP_Text badgeTxt = txt.GetComponent<TMP_Text>();
        badgeTxt.text = texto;
        badgeTxt.color = TextDark;
        badgeTxt.fontStyle = FontStyles.Bold;
        badgeTxt.fontSize = temTamanhoFixo ? 23 : 20;
        if (temTamanhoFixo)
        {
            RectTransform txtRT = txt.GetComponent<RectTransform>();
            txtRT.sizeDelta = new Vector2(115f, txtRT.sizeDelta.y > 0 ? txtRT.sizeDelta.y : 30f);
        }
    }

    private static void DeixarSoUm(Transform raiz, string nome, Transform manter)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nome && t != manter)
                t.gameObject.SetActive(false);
        }
    }

    private static void DesativarCard(Transform cardPai, string nome)
    {
        Transform t = cardPai.Find(nome);
        if (t == null)
        {
            // Pode estar dentro do Content do ScrollView em vez de direto no Card
            Transform content = FindDeepChild(cardPai, "Content");
            if (content != null) t = content.Find(nome);
        }
        if (t != null) t.gameObject.SetActive(false);
    }

    private static void MontarAbaNav(Transform navBar, string nome, string nomeIcone, string texto, bool ativa)
    {
        GameObject aba = GetOrCreate(navBar, nome, typeof(Image));
        EstilizarAbaNav(aba.transform, nomeIcone, texto, ativa);
    }

    private static void EstilizarAbaNav(Transform aba, string nomeIcone, string texto, bool ativa)
    {
        Image abaImg = aba.GetComponent<Image>();
        if (abaImg == null) abaImg = aba.gameObject.AddComponent<Image>();
        ApplySprite(abaImg, "button-pill-filled");
        abaImg.color = ativa ? BlueTabActive : new Color(0, 0, 0, 0);

        HorizontalLayoutGroup hlg = aba.GetComponent<HorizontalLayoutGroup>();
        if (hlg == null) hlg = aba.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 8;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        // Limpa ícone/texto antigos que possam existir de uma execução anterior com nomes diferentes
        Transform iconeAntigo = aba.Find("AbaIcon");
        GameObject icone = iconeAntigo != null ? iconeAntigo.gameObject : GetOrCreate(aba, "AbaIcon", typeof(Image));
        Image iconeImg = icone.GetComponent<Image>();
        if (iconeImg == null) iconeImg = icone.AddComponent<Image>();
        ApplySprite(iconeImg, nomeIcone);
        iconeImg.color = White;
        LayoutElement iconeLE = icone.GetComponent<LayoutElement>();
        if (iconeLE == null) iconeLE = icone.AddComponent<LayoutElement>();
        iconeLE.preferredWidth = 32f;
        iconeLE.preferredHeight = 32f;

        Transform txtAntigo = aba.Find("AbaText");
        GameObject txt = txtAntigo != null ? txtAntigo.gameObject : GetOrCreate(aba, "AbaText", typeof(TextMeshProUGUI));
        TMP_Text abaTxt = txt.GetComponent<TMP_Text>();
        if (abaTxt == null) abaTxt = txt.AddComponent<TextMeshProUGUI>();
        abaTxt.text = texto;
        abaTxt.color = White;
        abaTxt.fontStyle = FontStyles.Bold;
        abaTxt.fontSize = 24;

        // Remove texto/ícone antigos que não sejam os que a gente acabou de configurar
        // (ex: "Text (TMP)" e o ícone original que já existiam no BotaoRanking)
        foreach (Transform filho in aba)
        {
            if (filho == icone.transform || filho == txt.transform) continue;
            filho.gameObject.SetActive(false);
        }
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

    // Anchors relativos à TELA INTEIRA (720x1560), pra elementos fora do Card (cabeçalho)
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

    // Anchors relativos ao CARD (área branca), pra título/busca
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