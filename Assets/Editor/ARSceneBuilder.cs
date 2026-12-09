using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using TMPro;
using System.Collections.Generic;

public class ARSceneBuilder
{
    private static readonly Color White    = Color.white;
    private static readonly Color BlueStrong = new Color32(0x38, 0x8A, 0xF8, 0xFF);
    private static readonly Color TextDark = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray = new Color32(0x6B, 0x72, 0x80, 0xFF);
    private static readonly Color SearchBarGray = new Color32(0xF3, 0xF5, 0xF7, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const float ScreenW = 720f, ScreenH = 1560f;

    [MenuItem("Tools/AR Screen/Rebuild Visual - Parte 1 (Início)")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("ARCanvas");
        if (canvasGO == null)
        {
            Debug.LogError("ARCanvas não encontrado. Abra a ARScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        // ---------- 1. Overlay "Aponte para uma superfície plana" (imagem única) ----------
        GameObject scanOverlay = GetOrCreate(canvas, "ScanOverlay", typeof(Image));
        RectTransform scanOverlayRT = scanOverlay.GetComponent<RectTransform>();
        scanOverlayRT.anchorMin = new Vector2(0.5f, 0.5f);
        scanOverlayRT.anchorMax = new Vector2(0.5f, 0.5f);
        scanOverlayRT.pivot = new Vector2(0.5f, 0.5f);
        scanOverlayRT.sizeDelta = new Vector2(620f, 420f);
        scanOverlayRT.anchoredPosition = new Vector2(0f, 90f); // um pouco acima do centro da tela
        Image scanOverlayImg = scanOverlay.GetComponent<Image>();
        scanOverlayImg.preserveAspect = true;
        ApplySprite(scanOverlayImg, "ar-scan-overlay");
        scanOverlayImg.type = Image.Type.Simple;

        // ---------- 2. Botão "Entrar na Reunião" (reaproveita o StartMissionButton já existente) ----------
        Transform startBtnT = canvas.Find("StartMissionButton");
        if (startBtnT != null)
        {
            RectTransform startBtnRT = startBtnT.GetComponent<RectTransform>();
            startBtnRT.anchorMin = new Vector2(0.5f, 0f);
            startBtnRT.anchorMax = new Vector2(0.5f, 0f);
            startBtnRT.pivot = new Vector2(0.5f, 0f);
            startBtnRT.sizeDelta = new Vector2(656f, 96f);
            startBtnRT.anchoredPosition = new Vector2(0f, 60f);

            Image startBtnImg = startBtnT.GetComponent<Image>();
            if (startBtnImg == null) startBtnImg = startBtnT.gameObject.AddComponent<Image>();
            startBtnImg.color = BlueStrong;
            ApplySprite(startBtnImg, "button-pill-filled");

            TMP_Text startBtnTxt = startBtnT.GetComponentInChildren<TMP_Text>(true);
            if (startBtnTxt != null)
            {
                startBtnTxt.gameObject.SetActive(true);
                startBtnTxt.text = "Entrar na Reunião";
                startBtnTxt.color = White;
                startBtnTxt.fontStyle = FontStyles.Bold;
                startBtnTxt.fontSize = 32;
                startBtnTxt.alignment = TextAlignmentOptions.Center;
            }
        }

        // ---------- 3. Botão "X" (fechar / voltar pra BriefingScene) ----------
        GameObject botaoFechar = GetOrCreate(canvas, "BotaoFechar", typeof(Button), typeof(Image));
        RectTransform botaoFecharRT = botaoFechar.GetComponent<RectTransform>();
        botaoFecharRT.anchorMin = new Vector2(1f, 1f);
        botaoFecharRT.anchorMax = new Vector2(1f, 1f);
        botaoFecharRT.pivot = new Vector2(1f, 1f);
        botaoFecharRT.sizeDelta = new Vector2(56f, 56f);
        botaoFecharRT.anchoredPosition = new Vector2(-32f, -48f);
        Image botaoFecharImg = botaoFechar.GetComponent<Image>();
        botaoFecharImg.color = new Color(0, 0, 0, 0); // fundo invisível — só o ícone aparece

        GameObject xIcone = GetOrCreate(botaoFechar.transform, "Icone", typeof(Image));
        Stretch(xIcone.GetComponent<RectTransform>());
        Image xIconeImg = xIcone.GetComponent<Image>();
        bool temIconeX = ApplySprite(xIconeImg, "icon-close");
        if (!temIconeX) ApplySprite(xIconeImg, "icon-back"); // fallback com o que já existe
        xIconeImg.color = White;
        xIconeImg.type = Image.Type.Simple;

        // Conecta o clique: sempre volta pra BriefingScene (usa um método de verdade do
        // ARSceneController — antes eu tinha usado uma função anônima aqui, que não
        // funciona com AddPersistentListener e quebrava o clique)
        ARSceneController arSceneController = Object.FindObjectOfType<ARSceneController>(true);
        Button botaoFecharBtn = botaoFechar.GetComponent<Button>();
        for (int i = botaoFecharBtn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(botaoFecharBtn.onClick, i);
        if (arSceneController != null)
            UnityEventTools.AddPersistentListener(botaoFecharBtn.onClick, arSceneController.OnFecharButtonClicked);

        // ---------- 3.5 Popup de confirmação de "Sair" (não existia ainda nessa cena) ----------
        GameObject popup = GetOrCreate(canvas, "PopupConfirmacaoSair", typeof(Image));
        popup.transform.SetAsLastSibling();
        RectTransform popupRT = popup.GetComponent<RectTransform>();
        Stretch(popupRT);
        Image popupBgImg = popup.GetComponent<Image>();
        popupBgImg.sprite = null;
        popupBgImg.color = new Color(0, 0, 0, 0.5f);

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
        popupTxt.text = "Você vai sair da experiência de RA. Seu progresso será salvo. Deseja continuar?";
        popupTxt.color = TextGray;
        popupTxt.fontSize = 24;
        popupTxt.alignment = TextAlignmentOptions.TopLeft;
        popupTxt.enableWordWrapping = true;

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
            botaoSimImg.color = new Color32(0xEF, 0x44, 0x44, 0xFF);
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
            botaoNaoImg.color = White;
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

        popup.SetActive(false); // ARSceneController.cs ativa quando clicar no X

        // Conecta os cliques dos botões do popup (e reforça a conexão do próprio X e o
        // campo popupConfirmacaoSair) — precisa ser Persistent Listener, senão não salva
        if (arSceneController != null)
        {
            SerializedObject soAR = new SerializedObject(arSceneController);
            SerializedProperty popupProp = soAR.FindProperty("popupConfirmacaoSair");
            if (popupProp != null) popupProp.objectReferenceValue = popup;
            soAR.ApplyModifiedProperties();

            Button botaoSimBtn = botaoSim.GetComponent<Button>();
            for (int i = botaoSimBtn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(botaoSimBtn.onClick, i);
            UnityEventTools.AddPersistentListener(botaoSimBtn.onClick, arSceneController.OnConfirmarSairClicked);

            Button botaoNaoBtn = botaoNao.GetComponent<Button>();
            for (int i = botaoNaoBtn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(botaoNaoBtn.onClick, i);
            UnityEventTools.AddPersistentListener(botaoNaoBtn.onClick, arSceneController.OnCancelarSairClicked);
        }

        // ---------- 4. Aplica a fonte Instrument Sans em tudo (se algum texto sobrar visível) ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        // ---------- 5. Conecta o ScanOverlay no ARImageController.cs, pra sumir quando detectar o QR ----------
        ARImageController arImageController = Object.FindObjectOfType<ARImageController>(true);
        if (arImageController != null)
        {
            SerializedObject so = new SerializedObject(arImageController);
            SerializedProperty prop = so.FindProperty("scanOverlay");
            if (prop != null) prop.objectReferenceValue = scanOverlay;
            so.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        Debug.Log("ARScene (Parte 1) reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
    }

    [MenuItem("Tools/AR Screen/Rebuild Visual - Parte 2 (Dialogo)")]
    public static void RebuildDialogo()
    {
        GameObject canvasGO = GameObject.Find("ARCanvas");
        if (canvasGO == null)
        {
            Debug.LogError("ARCanvas não encontrado. Abra a ARScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        Transform dialoguePanelT = canvas.Find("DialoguePanel");
        if (dialoguePanelT == null)
        {
            Debug.LogError("DialoguePanel não encontrado dentro do ARCanvas.");
            return;
        }
        GameObject dialoguePanel = dialoguePanelT.gameObject;

        // ---------- 1. Card branco na parte de baixo ----------
        Image painelImg = dialoguePanel.GetComponent<Image>();
        if (painelImg == null) painelImg = dialoguePanel.AddComponent<Image>();
        RectTransform painelRT = dialoguePanel.GetComponent<RectTransform>();
        painelRT.anchorMin = new Vector2(0f, 0f);
        painelRT.anchorMax = new Vector2(1f, 0f);
        painelRT.pivot = new Vector2(0.5f, 0f);
        painelRT.sizeDelta = new Vector2(0f, 590f);
        painelRT.anchoredPosition = Vector2.zero;
        painelImg.color = White;
        ApplySprite(painelImg, "card-rounded");

        // "Chat da reunião" (título, novo — não existia)
        GameObject titulo = GetOrCreate(dialoguePanel.transform, "TituloChatText", typeof(TextMeshProUGUI));
        titulo.transform.SetAsFirstSibling();
        RectTransform tituloRT = titulo.GetComponent<RectTransform>();
        tituloRT.anchorMin = new Vector2(0f, 1f);
        tituloRT.anchorMax = new Vector2(1f, 1f);
        tituloRT.pivot = new Vector2(0.5f, 1f);
        tituloRT.sizeDelta = new Vector2(-64f, 56f);
        tituloRT.anchoredPosition = new Vector2(0f, -36f);
        TMP_Text tituloTxt = titulo.GetComponent<TMP_Text>();
        tituloTxt.text = "Chat da reunião";
        tituloTxt.color = TextDark;
        tituloTxt.fontStyle = FontStyles.Bold;
        tituloTxt.fontSize = 36;
        tituloTxt.alignment = TextAlignmentOptions.MidlineLeft;

        // "Bot Educacional" (nome do personagem)
        Transform nomeT = dialoguePanel.transform.Find("CharacterNameText");
        if (nomeT != null)
        {
            RectTransform nomeRT = nomeT.GetComponent<RectTransform>();
            nomeRT.anchorMin = new Vector2(0f, 1f);
            nomeRT.anchorMax = new Vector2(1f, 1f);
            nomeRT.pivot = new Vector2(0.5f, 1f);
            nomeRT.sizeDelta = new Vector2(-64f - 96f, 32f);
            nomeRT.anchoredPosition = new Vector2(96f, -108f); // desloca pra direita, deixa espaço pro avatar embaixo dele
            TMP_Text nomeTxt = nomeT.GetComponent<TMP_Text>();
            nomeTxt.color = TextGray;
            nomeTxt.fontSize = 24;
            nomeTxt.alignment = TextAlignmentOptions.MidlineLeft;
        }

        // Avatar (novo — não existia)
        GameObject avatar = GetOrCreate(dialoguePanel.transform, "AvatarPersonagem", typeof(Image));
        RectTransform avatarRT = avatar.GetComponent<RectTransform>();
        avatarRT.anchorMin = new Vector2(0f, 1f);
        avatarRT.anchorMax = new Vector2(0f, 1f);
        avatarRT.pivot = new Vector2(0f, 1f);
        avatarRT.sizeDelta = new Vector2(64f, 64f);
        avatarRT.anchoredPosition = new Vector2(32f, -150f);
        Image avatarImg = avatar.GetComponent<Image>();
        avatarImg.preserveAspect = true;
        avatarImg.type = Image.Type.Simple;

        // Balão de fala (fundo cinza claro, cantos arredondados)
        Transform textoT = dialoguePanel.transform.Find("DialogueText");
        if (textoT != null)
        {
            Transform balaoT = dialoguePanel.transform.Find("BalaoFala");
            GameObject balao = balaoT != null ? balaoT.gameObject
                : GetOrCreate(dialoguePanel.transform, "BalaoFala", typeof(Image));
            balao.transform.SetSiblingIndex(avatar.transform.GetSiblingIndex()); // logo depois do avatar
            RectTransform balaoRT = balao.GetComponent<RectTransform>();
            balaoRT.anchorMin = new Vector2(0f, 1f);
            balaoRT.anchorMax = new Vector2(1f, 1f);
            balaoRT.pivot = new Vector2(0.5f, 1f);
            balaoRT.sizeDelta = new Vector2(-96f - 32f, 220f);
            balaoRT.anchoredPosition = new Vector2(96f, -150f);
            Image balaoImg = balao.GetComponent<Image>();
            balaoImg.color = SearchBarGray;
            ApplySprite(balaoImg, "input-rounded");

            textoT.SetParent(balao.transform, true);
            RectTransform textoRT = textoT.GetComponent<RectTransform>();
            textoRT.anchorMin = Vector2.zero;
            textoRT.anchorMax = Vector2.one;
            textoRT.offsetMin = new Vector2(24f, 20f);
            textoRT.offsetMax = new Vector2(-24f, -20f);
            TMP_Text textoTxt = textoT.GetComponent<TMP_Text>();
            textoTxt.color = TextDark;
            textoTxt.fontSize = 26;
            textoTxt.alignment = TextAlignmentOptions.TopLeft;
            textoTxt.enableWordWrapping = true;
        }

        // ---------- 2. Bolinhas de progresso (template escondido, instanciado em tempo real) ----------
        GameObject dotsContainer = GetOrCreate(dialoguePanel.transform, "DotsContainer", typeof(HorizontalLayoutGroup));
        RectTransform dotsRT = dotsContainer.GetComponent<RectTransform>();
        dotsRT.anchorMin = new Vector2(0.5f, 0f);
        dotsRT.anchorMax = new Vector2(0.5f, 0f);
        dotsRT.pivot = new Vector2(0.5f, 0f);
        dotsRT.sizeDelta = new Vector2(200f, 24f);
        dotsRT.anchoredPosition = new Vector2(0f, 60f);
        HorizontalLayoutGroup dotsLayout = dotsContainer.GetComponent<HorizontalLayoutGroup>();
        dotsLayout.spacing = 12;
        dotsLayout.childAlignment = TextAnchor.MiddleCenter;
        dotsLayout.childControlWidth = false;
        dotsLayout.childControlHeight = false;

        GameObject dotTemplate = GetOrCreate(dialoguePanel.transform, "DotTemplate", typeof(Image));
        RectTransform dotTemplateRT = dotTemplate.GetComponent<RectTransform>();
        dotTemplateRT.sizeDelta = new Vector2(14f, 14f);
        Image dotTemplateImg = dotTemplate.GetComponent<Image>();
        ApplySprite(dotTemplateImg, "rank-badge-default");
        dotTemplateImg.type = Image.Type.Simple;
        dotTemplateImg.color = new Color32(0xD1, 0xD5, 0xDB, 0xFF);
        dotTemplate.SetActive(false); // fica só como molde — nunca aparece sozinho

        // ---------- 3. Botão "Voltar" (seta pra esquerda, novo) ----------
        GameObject voltarBtn = GetOrCreate(dialoguePanel.transform, "BotaoVoltarDialogo", typeof(Button), typeof(Image));
        RectTransform voltarRT = voltarBtn.GetComponent<RectTransform>();
        voltarRT.anchorMin = new Vector2(0f, 0f);
        voltarRT.anchorMax = new Vector2(0f, 0f);
        voltarRT.pivot = new Vector2(0f, 0f);
        voltarRT.sizeDelta = new Vector2(120f, 88f);
        voltarRT.anchoredPosition = new Vector2(32f, 40f);
        Image voltarImg = voltarBtn.GetComponent<Image>();
        bool temFundoVoltar = ApplySprite(voltarImg, "dialogo-btn-voltar");
        if (temFundoVoltar) { voltarImg.color = White; voltarImg.type = Image.Type.Simple; voltarImg.preserveAspect = true; }
        else
        {
            voltarImg.color = White; // fallback enquanto a imagem não existe
            ApplySprite(voltarImg, "button-pill-outline");

            // Só cria o ícone separado no modo reserva — a imagem de verdade já vem com a seta dentro
            GameObject voltarIcone = GetOrCreate(voltarBtn.transform, "Icone", typeof(Image));
            RectTransform voltarIconeRT = voltarIcone.GetComponent<RectTransform>();
            voltarIconeRT.anchorMin = new Vector2(0.5f, 0.5f);
            voltarIconeRT.anchorMax = new Vector2(0.5f, 0.5f);
            voltarIconeRT.sizeDelta = new Vector2(32f, 32f);
            voltarIconeRT.anchoredPosition = Vector2.zero;
            Image voltarIconeImg = voltarIcone.GetComponent<Image>();
            ApplySprite(voltarIconeImg, "icon-back");
            voltarIconeImg.color = BlueStrong;
            voltarIconeImg.type = Image.Type.Simple;
        }
        // Se já existir um "Icone" de uma execução anterior (modo reserva) e agora a
        // imagem de verdade estiver disponível, esconde ele — não precisa mais
        if (temFundoVoltar)
        {
            Transform voltarIconeAntigoT = voltarBtn.transform.Find("Icone");
            if (voltarIconeAntigoT != null) voltarIconeAntigoT.gameObject.SetActive(false);
        }

        // ---------- 4. Botão "Continuar" (seta pra direita, já existia como ContinueButton) ----------
        Transform continuarT = dialoguePanel.transform.Find("ContinueButton");
        if (continuarT != null)
        {
            RectTransform continuarRT = continuarT.GetComponent<RectTransform>();
            continuarRT.anchorMin = new Vector2(1f, 0f);
            continuarRT.anchorMax = new Vector2(1f, 0f);
            continuarRT.pivot = new Vector2(1f, 0f);
            continuarRT.sizeDelta = new Vector2(120f, 88f);
            continuarRT.anchoredPosition = new Vector2(-32f, 40f);
            Image continuarImg = continuarT.GetComponent<Image>();
            if (continuarImg == null) continuarImg = continuarT.gameObject.AddComponent<Image>();
            bool temFundoContinuar = ApplySprite(continuarImg, "dialogo-btn-continuar");
            if (temFundoContinuar) { continuarImg.color = White; continuarImg.type = Image.Type.Simple; continuarImg.preserveAspect = true; }
            else
            {
                continuarImg.color = BlueStrong; // fallback enquanto a imagem não existe
                ApplySprite(continuarImg, "button-pill-filled");

                Transform continuarIconeT = continuarT.Find("Icone");
                GameObject continuarIcone = continuarIconeT != null ? continuarIconeT.gameObject
                    : GetOrCreate(continuarT, "Icone", typeof(Image));
                RectTransform continuarIconeRT = continuarIcone.GetComponent<RectTransform>();
                continuarIconeRT.anchorMin = new Vector2(0.5f, 0.5f);
                continuarIconeRT.anchorMax = new Vector2(0.5f, 0.5f);
                continuarIconeRT.sizeDelta = new Vector2(32f, 32f);
                continuarIconeRT.anchoredPosition = Vector2.zero;
                Image continuarIconeImg = continuarIcone.GetComponent<Image>();
                bool temIconeSeta = ApplySprite(continuarIconeImg, "icon-arrow-right");
                if (!temIconeSeta) ApplySprite(continuarIconeImg, "icon-back"); // fallback temporário
                continuarIconeImg.color = White;
                continuarIconeImg.type = Image.Type.Simple;
            }
            // Se já existir um ícone separado de uma execução anterior (modo reserva) e
            // agora a imagem de verdade estiver disponível, esconde ele
            if (temFundoContinuar)
            {
                Transform continuarIconeAntigoT = continuarT.Find("Icone");
                if (continuarIconeAntigoT != null) continuarIconeAntigoT.gameObject.SetActive(false);
            }

            // Esconde o texto antigo do botão, se tiver (agora é só ícone)
            TMP_Text continuarTxtAntigo = continuarT.GetComponentInChildren<TMP_Text>(true);
            if (continuarTxtAntigo != null) continuarTxtAntigo.gameObject.SetActive(false);
        }

        // ---------- 5. Fonte + conexão automática ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = dialoguePanel.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        DialogueManager dialogueManager = Object.FindObjectOfType<DialogueManager>(true);
        if (dialogueManager != null)
        {
            SerializedObject so = new SerializedObject(dialogueManager);
            AtribuirObjeto(so, "avatarImage", avatarImg);
            AtribuirObjeto(so, "voltarButton", voltarBtn.GetComponent<Button>());
            AtribuirObjeto(so, "dotsContainer", dotsContainer.transform);
            AtribuirObjeto(so, "dotPrefab", dotTemplate);
            AtribuirSprite(so, "avatarGerente", "avatar-gerente");
            AtribuirSprite(so, "avatarCliente", "avatar-cliente");
            AtribuirSprite(so, "avatarBot", "avatar-bot");
            AtribuirSprite(so, "dotSpriteAtivo", "dot-ativo");
            AtribuirSprite(so, "dotSpriteInativo", "dot-inativo");
            so.ApplyModifiedProperties();

            Button voltarButtonComp = voltarBtn.GetComponent<Button>();
            for (int i = voltarButtonComp.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(voltarButtonComp.onClick, i);
            UnityEventTools.AddPersistentListener(voltarButtonComp.onClick, dialogueManager.OnVoltarButtonClicked);
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        Debug.Log("ARScene (Parte 2 - Diálogo) reconstruída com sucesso!");
    }

    private static void AtribuirSprite(SerializedObject so, string nomeCampo, string nomeArquivo)
    {
        SerializedProperty prop = so.FindProperty(nomeCampo);
        if (prop == null) return;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconsPath + nomeArquivo + ".png");
        if (sprite != null) prop.objectReferenceValue = sprite;
    }

    private static void AtribuirObjeto(SerializedObject so, string nomeCampo, Object valor)
    {
        SerializedProperty prop = so.FindProperty(nomeCampo);
        if (prop != null) prop.objectReferenceValue = valor;
    }

    [MenuItem("Tools/AR Screen/Rebuild Visual - Parte 3 (Feedback)")]
    public static void RebuildFeedback()
    {
        GameObject canvasGO = GameObject.Find("ARCanvas");
        if (canvasGO == null)
        {
            Debug.LogError("ARCanvas não encontrado. Abra a ARScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        Transform feedbackPanelT = canvas.Find("FeedbackPanel");
        if (feedbackPanelT == null)
        {
            Debug.LogError("FeedbackPanel não encontrado dentro do ARCanvas.");
            return;
        }
        GameObject feedbackPanel = feedbackPanelT.gameObject;

        // ---------- 1. Card branco na parte de baixo (mesmo esquema do DialoguePanel) ----------
        Image painelImg = feedbackPanel.GetComponent<Image>();
        if (painelImg == null) painelImg = feedbackPanel.AddComponent<Image>();
        RectTransform painelRT = feedbackPanel.GetComponent<RectTransform>();
        painelRT.anchorMin = new Vector2(0f, 0f);
        painelRT.anchorMax = new Vector2(1f, 0f);
        painelRT.pivot = new Vector2(0.5f, 0f);
        painelRT.sizeDelta = new Vector2(0f, 650f);
        painelRT.anchoredPosition = Vector2.zero;
        painelImg.color = White;
        ApplySprite(painelImg, "card-rounded");


        Transform consequenciaT = feedbackPanel.transform.Find("FeedbackConsequenceText");
        if (consequenciaT != null)
        {
            consequenciaT.SetAsFirstSibling();
            RectTransform consequenciaRT = consequenciaT.GetComponent<RectTransform>();
            consequenciaRT.anchorMin = new Vector2(0f, 1f);
            consequenciaRT.anchorMax = new Vector2(1f, 1f);
            consequenciaRT.pivot = new Vector2(0.5f, 1f);
            consequenciaRT.sizeDelta = new Vector2(-64f, 150f);
            consequenciaRT.anchoredPosition = new Vector2(0f, -36f);
            TMP_Text consequenciaTxt = consequenciaT.GetComponent<TMP_Text>();
            consequenciaTxt.color = TextDark;
            consequenciaTxt.fontStyle = FontStyles.Bold;
            consequenciaTxt.fontSize = 36;
            consequenciaTxt.alignment = TextAlignmentOptions.TopLeft;
            consequenciaTxt.enableWordWrapping = true;
        }

        // ---------- 3. Balão da explicação (fundo cinza claro) ----------
        Transform explicacaoT = feedbackPanel.transform.Find("FeedbackExplanationText");
        if (explicacaoT != null)
        {
            Transform balaoT = feedbackPanel.transform.Find("BalaoExplicacao");
            GameObject balao = balaoT != null ? balaoT.gameObject
                : GetOrCreate(feedbackPanel.transform, "BalaoExplicacao", typeof(Image));
            balao.transform.SetSiblingIndex(1);
            RectTransform balaoRT = balao.GetComponent<RectTransform>();
            balaoRT.anchorMin = new Vector2(0f, 1f);
            balaoRT.anchorMax = new Vector2(1f, 1f);
            balaoRT.pivot = new Vector2(0.5f, 1f);
            balaoRT.sizeDelta = new Vector2(-64f, 260f);
            balaoRT.anchoredPosition = new Vector2(0f, -210f);
            Image balaoImg = balao.GetComponent<Image>();
            balaoImg.color = SearchBarGray;
            ApplySprite(balaoImg, "input-rounded");

            explicacaoT.SetParent(balao.transform, true);
            RectTransform explicacaoRT = explicacaoT.GetComponent<RectTransform>();
            explicacaoRT.anchorMin = Vector2.zero;
            explicacaoRT.anchorMax = Vector2.one;
            explicacaoRT.offsetMin = new Vector2(24f, 20f);
            explicacaoRT.offsetMax = new Vector2(-24f, -20f);
            TMP_Text explicacaoTxt = explicacaoT.GetComponent<TMP_Text>();
            explicacaoTxt.color = TextGray;
            explicacaoTxt.fontSize = 26;
            explicacaoTxt.alignment = TextAlignmentOptions.TopLeft;
            explicacaoTxt.enableWordWrapping = true;
        }

        // ---------- 4. Botão "Próxima fase" (imagem pronta, já com texto e seta dentro) ----------
        Transform nextStepT = feedbackPanel.transform.Find("NextStepButton");
        if (nextStepT != null)
        {
            RectTransform nextStepRT = nextStepT.GetComponent<RectTransform>();
            nextStepRT.anchorMin = new Vector2(0f, 0f);
            nextStepRT.anchorMax = new Vector2(0f, 0f);
            nextStepRT.pivot = new Vector2(0f, 0f);
            nextStepRT.sizeDelta = new Vector2(360f, 96f);
            nextStepRT.anchoredPosition = new Vector2(32f, 40f);
            Image nextStepImg = nextStepT.GetComponent<Image>();
            if (nextStepImg == null) nextStepImg = nextStepT.gameObject.AddComponent<Image>();
            bool temFundoProxima = ApplySprite(nextStepImg, "feedback-btn-proxima");
            if (temFundoProxima) { nextStepImg.color = White; nextStepImg.type = Image.Type.Simple; nextStepImg.preserveAspect = false; }
            else
            {
                nextStepImg.color = BlueStrong; // fallback enquanto a imagem não existe
                ApplySprite(nextStepImg, "button-pill-filled");
            }

            // Remove o Layout Group de execuções anteriores — a imagem já vem com
            // texto e seta prontos, não precisa mais montar isso por código
            HorizontalLayoutGroup nextStepLayoutAntigo = nextStepT.GetComponent<HorizontalLayoutGroup>();
            if (nextStepLayoutAntigo != null) Object.DestroyImmediate(nextStepLayoutAntigo);

            // Esconde texto e ícone separados de execuções anteriores (agora tudo
            // já vem dentro da imagem única)
            TMP_Text nextStepTxtAntigo = nextStepT.GetComponentInChildren<TMP_Text>(true);
            if (nextStepTxtAntigo != null) nextStepTxtAntigo.gameObject.SetActive(false);
            Transform nextStepIconeAntigoT = nextStepT.Find("Icone");
            if (nextStepIconeAntigoT != null) nextStepIconeAntigoT.gameObject.SetActive(false);
        }

        // ---------- 5. Fonte ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = feedbackPanel.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        Debug.Log("ARScene (Parte 3 - Feedback) reconstruída com sucesso!");
    }

    [MenuItem("Tools/AR Screen/Rebuild Visual - Parte 4 (Pergunta)")]
    public static void RebuildQuestion()
    {
        GameObject canvasGO = GameObject.Find("ARCanvas");
        if (canvasGO == null)
        {
            Debug.LogError("ARCanvas não encontrado. Abra a ARScene antes de rodar essa ferramenta.");
            return;
        }
        Transform canvas = canvasGO.transform;
        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();

        Transform questionPanelT = canvas.Find("QuestionPanel");
        if (questionPanelT == null)
        {
            Debug.LogError("QuestionPanel não encontrado dentro do ARCanvas.");
            return;
        }
        GameObject questionPanel = questionPanelT.gameObject;

        // ---------- 1. Card branco na parte de baixo (mesmo esquema do Dialogo/Feedback) ----------
        // Altura inicial calculada pro caso de 3 alternativas (o pior caso) — em Play o
        // QuestionManager recalcula isso na hora, de acordo com a pergunta atual (2 ou 3 opções).
        Image painelImg = questionPanel.GetComponent<Image>();
        if (painelImg == null) painelImg = questionPanel.AddComponent<Image>();
        RectTransform painelRT = questionPanel.GetComponent<RectTransform>();
        painelRT.anchorMin = new Vector2(0f, 0f);
        painelRT.anchorMax = new Vector2(1f, 0f);
        painelRT.pivot = new Vector2(0.5f, 0f);
        painelRT.sizeDelta = new Vector2(0f, 756f);
        painelRT.anchoredPosition = Vector2.zero;
        painelImg.color = White;
        ApplySprite(painelImg, "card-rounded");

        // ---------- 2. Título "Decisões do projeto" ----------
        GameObject titulo = GetOrCreate(questionPanel.transform, "TituloQuestaoText", typeof(TextMeshProUGUI));
        titulo.transform.SetAsFirstSibling();
        RectTransform tituloRT = titulo.GetComponent<RectTransform>();
        tituloRT.anchorMin = new Vector2(0f, 1f);
        tituloRT.anchorMax = new Vector2(1f, 1f);
        tituloRT.pivot = new Vector2(0.5f, 1f);
        tituloRT.sizeDelta = new Vector2(-64f, 48f);
        tituloRT.anchoredPosition = new Vector2(0f, -32f);
        TMP_Text tituloTxt = titulo.GetComponent<TMP_Text>();
        tituloTxt.text = "Decisões do projeto";
        tituloTxt.color = TextDark;
        tituloTxt.fontStyle = FontStyles.Bold;
        tituloTxt.fontSize = 34;
        tituloTxt.alignment = TextAlignmentOptions.MidlineLeft;

        // ---------- 3. Subtítulo "Pergunta X de Y" (texto real é trocado em runtime pelo QuestionManager) ----------
        GameObject progresso = GetOrCreate(questionPanel.transform, "QuestionProgressText", typeof(TextMeshProUGUI));
        progresso.transform.SetSiblingIndex(1);
        RectTransform progressoRT = progresso.GetComponent<RectTransform>();
        progressoRT.anchorMin = new Vector2(0f, 1f);
        progressoRT.anchorMax = new Vector2(1f, 1f);
        progressoRT.pivot = new Vector2(0.5f, 1f);
        progressoRT.sizeDelta = new Vector2(-64f, 32f);
        progressoRT.anchoredPosition = new Vector2(0f, -76f);
        TMP_Text progressoTxt = progresso.GetComponent<TMP_Text>();
        progressoTxt.text = "Pergunta 1 de 5";
        progressoTxt.color = TextGray;
        progressoTxt.fontSize = 24;
        progressoTxt.alignment = TextAlignmentOptions.MidlineLeft;

        // ---------- 4. Texto da pergunta ----------
        Transform questionTextT = questionPanel.transform.Find("QuestionText");
        TMP_Text questionTMP = null;
        if (questionTextT != null)
        {
            questionTextT.SetSiblingIndex(2);
            RectTransform questionTextRT = questionTextT.GetComponent<RectTransform>();
            questionTextRT.anchorMin = new Vector2(0f, 1f);
            questionTextRT.anchorMax = new Vector2(1f, 1f);
            questionTextRT.pivot = new Vector2(0.5f, 1f);
            questionTextRT.sizeDelta = new Vector2(-64f, 100f);
            questionTextRT.anchoredPosition = new Vector2(0f, -124f);
            questionTMP = questionTextT.GetComponent<TMP_Text>();
            questionTMP.color = TextDark;
            questionTMP.fontStyle = FontStyles.Bold;
            questionTMP.fontSize = 30;
            questionTMP.alignment = TextAlignmentOptions.TopLeft;
            questionTMP.enableWordWrapping = true;
        }

        // ---------- 5. Container das alternativas (Vertical Layout — acomoda 2 ou 3 opções) ----------
        GameObject answerContainer = GetOrCreate(questionPanel.transform, "AnswerListContainer", typeof(VerticalLayoutGroup));
        answerContainer.transform.SetSiblingIndex(3);
        RectTransform answerContainerRT = answerContainer.GetComponent<RectTransform>();
        answerContainerRT.anchorMin = new Vector2(0f, 1f);
        answerContainerRT.anchorMax = new Vector2(1f, 1f);
        answerContainerRT.pivot = new Vector2(0.5f, 1f);
        answerContainerRT.sizeDelta = new Vector2(-64f, 340f); // altura pra 3 itens; recalculada em runtime
        answerContainerRT.anchoredPosition = new Vector2(0f, -240f);
        VerticalLayoutGroup answerLayout = answerContainer.GetComponent<VerticalLayoutGroup>();
        answerLayout.spacing = 20f;
        answerLayout.childAlignment = TextAnchor.UpperCenter;
        answerLayout.childControlWidth = true;
        answerLayout.childControlHeight = false;
        answerLayout.childForceExpandWidth = true;
        answerLayout.childForceExpandHeight = false;

        string[] nomesAlternativas = { "AnswerButton1", "AnswerButton2", "AnswerButton3" };
        List<Image> answerImagesList = new List<Image>();
        foreach (string nome in nomesAlternativas)
        {
            // Na primeira execução os AnswerButton1/2/3 ainda são filhos diretos do
            // QuestionPanel. A partir da segunda, já foram reparentados pra dentro do
            // AnswerListContainer (linha abaixo) — por isso procura nos dois lugares.
            Transform answerT = questionPanel.transform.Find(nome);
            if (answerT == null) answerT = answerContainer.transform.Find(nome);
            if (answerT == null) continue;

            answerT.SetParent(answerContainer.transform, true);

            LayoutElement answerLE = answerT.GetComponent<LayoutElement>();
            if (answerLE == null) answerLE = answerT.gameObject.AddComponent<LayoutElement>();
            answerLE.preferredHeight = 100f;
            answerLE.minHeight = 100f;

            // Remove o IconeCheck de execuções anteriores, se existir
            Transform checkIconeAntigoT = answerT.Find("IconeCheck");
            if (checkIconeAntigoT != null) Object.DestroyImmediate(checkIconeAntigoT.gameObject);

            Image answerImg = answerT.GetComponent<Image>();
            if (answerImg == null) answerImg = answerT.gameObject.AddComponent<Image>();
            ApplySprite(answerImg, "questao-opcao-default");
            answerImg.color = White;

            answerImagesList.Add(answerImg);

            // Sem tint automático de clique — quem controla a cor agora é o QuestionManager,
            // trocando o sprite inteiro (Default/Selecionada/Certo/Errado)
            Button answerBtnComp = answerT.GetComponent<Button>();
            if (answerBtnComp != null) answerBtnComp.transition = Selectable.Transition.None;

            TMP_Text answerTxt = answerT.GetComponentInChildren<TMP_Text>(true);
            if (answerTxt != null)
            {
                RectTransform answerTxtRT = answerTxt.GetComponent<RectTransform>();
                answerTxtRT.anchorMin = new Vector2(0f, 0f);
                answerTxtRT.anchorMax = new Vector2(1f, 1f);
                answerTxtRT.offsetMin = new Vector2(96f, 0f); // espaço reservado pro check que já vem no PNG
                answerTxtRT.offsetMax = new Vector2(-32f, 0f);
                answerTxt.color = TextDark;
                answerTxt.fontSize = 26;
                answerTxt.alignment = TextAlignmentOptions.MidlineLeft;
                answerTxt.enableWordWrapping = true;
            }
        }

        // ---------- 6. Botão "Confirmar seleção" (novo — largura cheia, embaixo) ----------
        Transform confirmT = questionPanel.transform.Find("ConfirmButton");
        GameObject confirmGO = confirmT != null ? confirmT.gameObject
            : GetOrCreate(questionPanel.transform, "ConfirmButton", typeof(Button), typeof(Image));
        RectTransform confirmRT = confirmGO.GetComponent<RectTransform>();
        confirmRT.anchorMin = new Vector2(0f, 0f);
        confirmRT.anchorMax = new Vector2(1f, 0f);
        confirmRT.pivot = new Vector2(0.5f, 0f);
        confirmRT.sizeDelta = new Vector2(-64f, 96f);
        confirmRT.anchoredPosition = new Vector2(0f, 40f);
        Image confirmImg = confirmGO.GetComponent<Image>();
        if (confirmImg == null) confirmImg = confirmGO.AddComponent<Image>();
        bool temFundoConfirm = ApplySprite(confirmImg, "questao-btn-inativo");
        if (temFundoConfirm) { confirmImg.color = White; confirmImg.type = Image.Type.Simple; confirmImg.preserveAspect = false; }
        else
        {
            confirmImg.color = SearchBarGray; // fallback enquanto a imagem não existe
            ApplySprite(confirmImg, "button-pill-filled");
        }
        Button confirmBtnComp = confirmGO.GetComponent<Button>();
        if (confirmBtnComp != null) confirmBtnComp.transition = Selectable.Transition.None;

        // Esconde texto separado de execuções anteriores — o texto já vem dentro do PNG
        TMP_Text confirmTxtAntigo = confirmGO.GetComponentInChildren<TMP_Text>(true);
        if (confirmTxtAntigo != null) confirmTxtAntigo.gameObject.SetActive(false);

        // ---------- 7. Fonte ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = questionPanel.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        // ---------- 8. Conecta tudo no QuestionManager ----------
        QuestionManager questionManager = Object.FindObjectOfType<QuestionManager>(true);
        if (questionManager != null)
        {
            SerializedObject so = new SerializedObject(questionManager);
            AtribuirObjeto(so, "questionProgressText", progressoTxt);
            AtribuirObjeto(so, "confirmButton", confirmBtnComp);
            AtribuirObjeto(so, "confirmButtonImage", confirmImg);

            SerializedProperty answerImagesProp = so.FindProperty("answerImages");
            if (answerImagesProp != null)
            {
                answerImagesProp.arraySize = answerImagesList.Count;
                for (int i = 0; i < answerImagesList.Count; i++)
                    answerImagesProp.GetArrayElementAtIndex(i).objectReferenceValue = answerImagesList[i];
            }

            AtribuirObjeto(so, "answerContainerRT", answerContainerRT);

            AtribuirSprite(so, "spriteOpcaoDefault", "questao-opcao-default");
            AtribuirSprite(so, "spriteOpcaoSelecionada", "questao-opcao-selecionada");
            AtribuirSprite(so, "spriteOpcaoCerto", "questao-opcao-certo");
            AtribuirSprite(so, "spriteOpcaoErrado", "questao-opcao-errado");
            AtribuirSprite(so, "spriteBtnInativo", "questao-btn-inativo");
            AtribuirSprite(so, "spriteBtnSelecionado", "questao-btn-selecionado");
            AtribuirSprite(so, "spriteBtnCerto", "questao-btn-certo");
            AtribuirSprite(so, "spriteBtnErrado", "questao-btn-errado");

            so.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        Debug.Log("ARScene (Parte 4 - Pergunta) reconstruída com sucesso!");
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