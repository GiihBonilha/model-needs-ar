using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using TMPro;

public class RankingSceneBuilder
{
    private static readonly Color BlueStrong    = new Color32(0x38, 0x8A, 0xF8, 0xFF);
    private static readonly Color BlueLight     = new Color32(0xE8, 0xF2, 0xFF, 0xFF);
    private static readonly Color BlueTabActive = new Color32(0x7A, 0xB4, 0xF8, 0xFF);
    private static readonly Color White         = Color.white;
    private static readonly Color TextDark      = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray      = new Color32(0x6B, 0x72, 0x80, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const float CardTopImg = 212f, CardBottomImg = 1012f, ScreenH = 1560f, ScreenW = 720f;

    [MenuItem("Tools/Ranking Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a RankingScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        // ---------- 1. Fundos ----------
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

        string[] paraDentroDoCard = { "TituloTexto", "RankingScrollView" };
        foreach (string nome in paraDentroDoCard)
        {
            Transform t = canvas.Find(nome);
            if (t != null) t.SetParent(card.transform, true);
        }

        // ---------- 3. Cabeçalho: avatar, saudação e Sair (mesmo esquema da MissionScene) ----------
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
        avatarImg.type = Image.Type.Simple; // evita o 9-slice distorcer a foto

        GameObject nomeUsuario = GetOrCreate(canvas, "PlayerNameText", typeof(TextMeshProUGUI));
        nomeUsuario.transform.SetSiblingIndex(4);
        SetAnchorsFromImg(nomeUsuario.GetComponent<RectTransform>(), 165, 600, 60, 170);
        TMP_Text nomeTxt = nomeUsuario.GetComponent<TMP_Text>();
        nomeTxt.color = White;
        nomeTxt.fontSize = 32;
        nomeTxt.enableWordWrapping = false;
        nomeTxt.alignment = TextAlignmentOptions.TopLeft;
        nomeTxt.text = "<size=60%>Olá,</size>\n<b>" + PlayerPrefs.GetString("CurrentPlayer", "") + "!</b>";

        GameObject sair = GetOrCreate(canvas, "BotaoSair", typeof(Button), typeof(Image));
        sair.transform.SetSiblingIndex(5);
        SetAnchorsFromImg(sair.GetComponent<RectTransform>(), 470, 640, 60, 104);
        Image sairFundoImg = sair.GetComponent<Image>();
        sairFundoImg.sprite = null;
        sairFundoImg.color = new Color(0, 0, 0, 0);

        HorizontalLayoutGroup sairLayout = sair.GetComponent<HorizontalLayoutGroup>();
        if (sairLayout == null) sairLayout = sair.AddComponent<HorizontalLayoutGroup>();
        sairLayout.childAlignment = TextAnchor.MiddleRight;
        sairLayout.spacing = 2;
        sairLayout.childControlWidth = true;
        sairLayout.childControlHeight = true;
        sairLayout.childForceExpandWidth = false;
        sairLayout.childForceExpandHeight = false;

        GameObject sairIcone = GetOrCreate(sair.transform, "Icone", typeof(Image));
        sairIcone.transform.SetSiblingIndex(0);
        Image sairIconeImg = sairIcone.GetComponent<Image>();
        ApplySprite(sairIconeImg, "icon-exit");
        sairIconeImg.color = White;
        LayoutElement sairIconeLE = sairIcone.GetComponent<LayoutElement>();
        if (sairIconeLE == null) sairIconeLE = sairIcone.AddComponent<LayoutElement>();
        sairIconeLE.preferredWidth = 28f;
        sairIconeLE.preferredHeight = 28f;

        GameObject sairTexto = GetOrCreate(sair.transform, "Texto", typeof(TextMeshProUGUI));
        TMP_Text sairTxt = sairTexto.GetComponent<TMP_Text>();
        sairTxt.text = "Sair";
        sairTxt.color = White;
        sairTxt.fontStyle = FontStyles.Bold;
        sairTxt.fontSize = 24;
        sairTxt.enableWordWrapping = false;
        sairTxt.overflowMode = TextOverflowModes.Overflow;
        LayoutElement sairTxtLE = sairTexto.GetComponent<LayoutElement>();
        if (sairTxtLE == null) sairTxtLE = sairTexto.AddComponent<LayoutElement>();
        sairTxtLE.preferredWidth = 100f;
        sairTxtLE.minWidth = 100f;

        // "BotaoVoltar" original não é mais usado (a navegação agora é pela barra inferior)
        Transform botaoVoltarT = canvas.Find("BotaoVoltar");
        if (botaoVoltarT != null) botaoVoltarT.gameObject.SetActive(false);

        // ---------- 4. Título "Ranking Geral" ----------
        Transform tituloT = card.transform.Find("TituloTexto");
        if (tituloT != null)
        {
            TMP_Text tituloTxt = tituloT.GetComponent<TMP_Text>();
            tituloTxt.text = "Ranking";
            tituloTxt.color = TextDark;
            tituloTxt.fontStyle = FontStyles.Bold;
            tituloTxt.fontSize = 46;
            tituloTxt.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchorsInsideCard(tituloT.GetComponent<RectTransform>(), 64, 656, 262, 306);
        }

        // ---------- 5. Cabeçalho da tabela (#, Usuário, Pontuação, Combo) ----------
        GameObject tabelaHeader = GetOrCreate(card.transform, "TabelaHeader", typeof(RectTransform));
        SetAnchorsInsideCard(tabelaHeader.GetComponent<RectTransform>(), 64, 656, 340, 380);

        CriarColunaHeader(tabelaHeader.transform, "#", 0, 60, TextAlignmentOptions.MidlineLeft);
        CriarColunaHeader(tabelaHeader.transform, "Usuário", 70, 300, TextAlignmentOptions.MidlineLeft);
        CriarColunaHeader(tabelaHeader.transform, "Pontuação", 380, 500, TextAlignmentOptions.MidlineLeft);
        CriarColunaHeader(tabelaHeader.transform, "Combo", 520, 592, TextAlignmentOptions.MidlineLeft);

        GameObject linhaDivisoria = GetOrCreate(tabelaHeader.transform, "Linha", typeof(Image));
        RectTransform linhaRT = linhaDivisoria.GetComponent<RectTransform>();
        linhaRT.anchorMin = new Vector2(0f, 0f);
        linhaRT.anchorMax = new Vector2(1f, 0f);
        linhaRT.pivot = new Vector2(0.5f, 0f);
        linhaRT.sizeDelta = new Vector2(0f, 1.5f);
        linhaRT.anchoredPosition = Vector2.zero;
        linhaDivisoria.GetComponent<Image>().color = new Color(0, 0, 0, 0.12f);

        // ---------- 6. ScrollView do ranking ----------
        Transform scrollT = card.transform.Find("RankingScrollView");
        if (scrollT != null)
        {
            SetAnchorsInsideCard(scrollT.GetComponent<RectTransform>(), 64, 656, 392, CardBottomImg - 20);
            ScrollRect scrollRect = scrollT.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
                scrollRect.movementType = ScrollRect.MovementType.Elastic;
            }
        }

        // ---------- 7. Barra de navegação inferior (mesmo tamanho da MissionScene) ----------
        GameObject navBar = GetOrCreate(canvas, "BottomNav", typeof(Image));
        RectTransform navRT = navBar.GetComponent<RectTransform>();
        navRT.anchorMin = new Vector2(0.5f, 0f);
        navRT.anchorMax = new Vector2(0.5f, 0f);
        navRT.pivot = new Vector2(0.5f, 0f);
        navRT.anchoredPosition = new Vector2(0f, 99f);
        navRT.sizeDelta = new Vector2(410f, 142f);
        Image navImg = navBar.GetComponent<Image>();
        navImg.color = White;
        navImg.type = Image.Type.Simple;
        navImg.preserveAspect = false;
        ApplySprite(navImg, "nav-bar");

        // Destaque atrás de "Ranking" (aba ativa aqui) — mesmo tamanho da MissionScene
        // (187 x 112), só que ancorado na DIREITA em vez da esquerda, já que quem fica
        // em destaque aqui é o Ranking, não o Missões
        GameObject tabActiveBg = GetOrCreate(navBar.transform, "TabActiveBg", typeof(Image));
        RectTransform tabActiveRT = tabActiveBg.GetComponent<RectTransform>();
        tabActiveRT.anchorMin = new Vector2(1f, 0.5f);
        tabActiveRT.anchorMax = new Vector2(1f, 0.5f);
        tabActiveRT.pivot = new Vector2(1f, 0.5f);
        tabActiveRT.sizeDelta = new Vector2(187f, 112f);
        tabActiveRT.anchoredPosition = new Vector2(-18.5f, 0f);
        Image tabActiveImg = tabActiveBg.GetComponent<Image>();
        tabActiveImg.color = White;
        tabActiveImg.type = Image.Type.Simple;
        ApplySprite(tabActiveImg, "tab-active-bg");

        // Aba "Missões" (à esquerda, sem destaque, leva de volta pra MissionScene)
        GameObject missoesTab = GetOrCreate(navBar.transform, "TabMissoes", typeof(Button), typeof(Image));
        RectTransform missoesRT = missoesTab.GetComponent<RectTransform>();
        missoesRT.anchorMin = new Vector2(0f, 0f);
        missoesRT.anchorMax = new Vector2(0.5f, 1f);
        missoesRT.offsetMin = Vector2.zero;
        missoesRT.offsetMax = Vector2.zero;
        Image missoesImg = missoesTab.GetComponent<Image>();
        if (missoesImg != null) missoesImg.color = new Color(0, 0, 0, 0);
        MontarConteudoAba(missoesTab.transform, "icon-flag", "Missões");

        // Aba "Ranking" (à direita, sobre o destaque)
        GameObject rankingTab = GetOrCreate(navBar.transform, "TabRanking", typeof(Button), typeof(Image));
        RectTransform rankingRT = rankingTab.GetComponent<RectTransform>();
        rankingRT.anchorMin = new Vector2(0.5f, 0f);
        rankingRT.anchorMax = new Vector2(1f, 1f);
        rankingRT.offsetMin = Vector2.zero;
        rankingRT.offsetMax = Vector2.zero;
        Image rankingTabImg = rankingTab.GetComponent<Image>();
        if (rankingTabImg != null) rankingTabImg.color = new Color(0, 0, 0, 0);
        MontarConteudoAba(rankingTab.transform, "icon-rank-result", "Ranking");

        // ---------- 7.5 Popup de confirmação de "Sair" — reconstrói do zero (mesmo
        // design/referência usado na MissionScene: título "Sair" + texto explicativo +
        // botão vermelho "Sim, sair agora" + botão branco "Voltar para o app") ----------
        GameObject popup = GetOrCreate(canvas, "PopupConfirmacao", typeof(Image));
        popup.transform.SetAsLastSibling(); // sempre por cima de tudo
        RectTransform popupRT = popup.GetComponent<RectTransform>();
        Stretch(popupRT);
        Image popupBgImg = popup.GetComponent<Image>();
        popupBgImg.sprite = null;
        popupBgImg.color = new Color(0, 0, 0, 0.5f); // fundo escurecido atrás do card

        // Limpa qualquer filho antigo (versão anterior do popup) antes de recriar do zero
        Transform popupCardAntigo = popup.transform.Find("PopupCard");
        if (popupCardAntigo != null) Object.DestroyImmediate(popupCardAntigo.gameObject);

        GameObject popupCard = GetOrCreate(popup.transform, "PopupCard", typeof(Image));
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
        GameObject popupTexto = GetOrCreate(popupCard.transform, "TextConfirmacao", typeof(TextMeshProUGUI));
        RectTransform popupTextoRT = popupTexto.GetComponent<RectTransform>();
        popupTextoRT.anchorMin = new Vector2(0f, 1f);
        popupTextoRT.anchorMax = new Vector2(1f, 1f);
        popupTextoRT.pivot = new Vector2(0.5f, 1f);
        popupTextoRT.sizeDelta = new Vector2(0f, 90f);
        popupTextoRT.anchoredPosition = new Vector2(0f, -96f);
        popupTextoRT.offsetMin = new Vector2(32f, popupTextoRT.offsetMin.y);
        popupTextoRT.offsetMax = new Vector2(-32f, popupTextoRT.offsetMax.y);
        TMP_Text popupTxt = popupTexto.GetComponent<TMP_Text>();
        popupTxt.text = "Você será desconectado deste dispositivo e seu progresso será salvo. Deseja continuar?";
        popupTxt.color = TextGray;
        popupTxt.fontSize = 24;
        popupTxt.alignment = TextAlignmentOptions.TopLeft;
        popupTxt.enableWordWrapping = true;

        // Botão vermelho "Sim, sair agora"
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

        // Botão branco "Voltar para o app"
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

        popup.SetActive(false); // RankingManager.cs controla quando aparece

        // ---------- 8. Aplica a fonte Instrument Sans em tudo ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        // Conecta os sprites das medalhas automaticamente no RankingManager.cs
        RankingManager rankingManager = canvasGO.GetComponentInChildren<RankingManager>(true);
        if (rankingManager != null)
        {
            SerializedObject so = new SerializedObject(rankingManager);
            AtribuirSprite(so, "medalOuro", "rank-medal-gold");
            AtribuirSprite(so, "medalPrata", "rank-medal-silver");
            AtribuirSprite(so, "medalBronze", "rank-medal-bronze");
            AtribuirSprite(so, "badgePadrao", "rank-badge-default");
            SerializedProperty popupProp = so.FindProperty("popupConfirmacao");
            if (popupProp != null) popupProp.objectReferenceValue = popup;
            so.ApplyModifiedProperties();

            // Conecta os cliques de verdade — precisa ser "Persistent Listener" (não
            // onClick.AddListener comum), senão não fica salvo na cena
            ConectarClique(sair.GetComponent<Button>(), rankingManager.OnSairButtonClicked);
            ConectarClique(missoesTab.GetComponent<Button>(), rankingManager.OnVoltarButtonClicked);
            ConectarClique(botaoSim.GetComponent<Button>(), rankingManager.OnConfirmarSairClicked);
            ConectarClique(botaoNao.GetComponent<Button>(), rankingManager.OnCancelarSairClicked);
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGO.GetComponent<RectTransform>());
        if (scrollT != null)
        {
            ScrollRect sr2 = scrollT.GetComponent<ScrollRect>();
            if (sr2 != null) sr2.verticalNormalizedPosition = 1f;
        }
        Debug.Log("RankingScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
    }

    private static void CriarColunaHeader(Transform pai, string texto, float x1, float x2, TextAlignmentOptions alinhamento)
    {
        GameObject col = GetOrCreate(pai, "Col_" + texto.Replace("ç", "c").Replace("á", "a").Replace("ã", "a"), typeof(TextMeshProUGUI));
        RectTransform colRT = col.GetComponent<RectTransform>();
        colRT.anchorMin = new Vector2(0f, 0f);
        colRT.anchorMax = new Vector2(0f, 1f);
        colRT.pivot = new Vector2(0f, 0.5f);
        colRT.sizeDelta = new Vector2(x2 - x1, 0f);
        colRT.anchoredPosition = new Vector2(x1, 0f);
        TMP_Text txt = col.GetComponent<TMP_Text>();
        txt.text = texto;
        txt.color = new Color32(0x6B, 0x72, 0x80, 0xFF);
        txt.fontSize = 24;
        txt.alignment = alinhamento;
    }

    private static void MontarConteudoAba(Transform aba, string nomeIcone, string texto)
    {
        Transform conteudoT = aba.Find("Conteudo");
        GameObject conteudo = conteudoT != null ? conteudoT.gameObject : GetOrCreate(aba, "Conteudo", typeof(VerticalLayoutGroup));
        RectTransform conteudoRT = conteudo.GetComponent<RectTransform>();
        Stretch(conteudoRT);
        VerticalLayoutGroup layout = conteudo.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = conteudo.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 2;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        GameObject icone = GetOrCreate(conteudo.transform, "Icone", typeof(Image));
        Image iconeImg = icone.GetComponent<Image>();
        ApplySprite(iconeImg, nomeIcone);
        iconeImg.color = White;
        LayoutElement iconeLE = icone.GetComponent<LayoutElement>();
        if (iconeLE == null) iconeLE = icone.AddComponent<LayoutElement>();
        iconeLE.preferredWidth = 28f;
        iconeLE.preferredHeight = 28f;

        GameObject texto2 = GetOrCreate(conteudo.transform, "Texto", typeof(TextMeshProUGUI));
        TMP_Text txt = texto2.GetComponent<TMP_Text>();
        txt.text = texto;
        txt.color = White;
        txt.fontStyle = FontStyles.Bold;
        txt.fontSize = 22;
    }

    private static void AtribuirSprite(SerializedObject so, string nomeCampo, string nomeArquivo)
    {
        SerializedProperty prop = so.FindProperty(nomeCampo);
        if (prop == null) return;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconsPath + nomeArquivo + ".png");
        if (sprite != null) prop.objectReferenceValue = sprite;
    }

    private static void ConectarClique(Button botao, UnityEngine.Events.UnityAction acao)
    {
        if (botao == null) return;
        // Limpa cliques antigos antes de adicionar (evita duplicar toda vez que roda o Rebuild)
        for (int i = botao.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(botao.onClick, i);
        UnityEventTools.AddPersistentListener(botao.onClick, acao);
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