using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using TMPro;

public class AdminSceneBuilder
{
    private static readonly Color BlueStrong    = new Color32(0x38, 0x8A, 0xF8, 0xFF);
    private static readonly Color BlueLight     = new Color32(0xE8, 0xF2, 0xFF, 0xFF);
    private static readonly Color BlueTabActive = new Color32(0x7A, 0xB4, 0xF8, 0xFF);
    private static readonly Color BlueSummary   = new Color32(0x7A, 0xB4, 0xF8, 0xFF);
    private static readonly Color White         = Color.white;
    private static readonly Color TextDark      = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray      = new Color32(0x6B, 0x72, 0x80, 0xFF);
    private static readonly Color SearchBarGray = new Color32(0xF3, 0xF5, 0xF7, 0xFF);
    private static readonly Color ConcluidoIcon = new Color32(0x34, 0xC7, 0x59, 0xFF); // verde
    private static readonly Color EmBreveIcon   = new Color32(0xEF, 0x44, 0x44, 0xFF); // vermelho
    private static readonly Color TrilhaCinza   = new Color32(0xE8, 0xE9, 0xEC, 0xFF); // fundo neutro da barra

    private const string IconsPath = "Assets/UI/Icons/";
    private const float CardTopImg = 408f, CardBottomImg = 1224f, ScreenH = 1560f, ScreenW = 720f;

    [MenuItem("Tools/Admin Screen/Rebuild Visual")]
    public static void Rebuild()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("Canvas não encontrado. Abra a AdminScene antes de rodar essa ferramenta.");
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

        // Objetos antigos da cena original que agora estão duplicados com os novos —
        // desativa todos (título, resumo antigo, os 3 botões de cima, botão voltar preto)
        string[] objetosAntigos = { "TituloText", "ResumoText", "BotaoAlunos", "BotaoGrafico", "BotaoTurmas", "BotaoVoltar" };
        foreach (string nomeAntigo in objetosAntigos)
        {
            Transform antigoT = canvas.Find(nomeAntigo);
            if (antigoT != null) antigoT.gameObject.SetActive(false);
        }

        // ---------- 2. Cabeçalho: avatar, saudação e Sair (mesmo esquema das outras telas) ----------
        GameObject avatar = GetOrCreate(canvas, "Avatar", typeof(Image));
        avatar.transform.SetSiblingIndex(2);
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

        GameObject nomeUsuario = GetOrCreate(canvas, "PlayerNameText", typeof(TextMeshProUGUI));
        nomeUsuario.transform.SetSiblingIndex(3);
        SetAnchorsFromImg(nomeUsuario.GetComponent<RectTransform>(), 165, 600, 60, 170);
        TMP_Text nomeTxt = nomeUsuario.GetComponent<TMP_Text>();
        nomeTxt.color = White;
        nomeTxt.fontSize = 32;
        nomeTxt.enableWordWrapping = false;
        nomeTxt.alignment = TextAlignmentOptions.TopLeft;
        nomeTxt.text = "<size=60%>Olá,</size>\n<b>" + PlayerPrefs.GetString("ProfessorNome", "Professor") + "!</b>";

        GameObject sair = GetOrCreate(canvas, "BotaoSair", typeof(Button), typeof(Image));
        sair.transform.SetSiblingIndex(4);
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
        // (o clique do Sair é conectado mais abaixo, junto com o resto — precisa do
        // AdminManager já encontrado, e usar um método de verdade, não uma função anônima)

        // ---------- 3. Barra de resumo (30 Alunos | anel de progresso + Média) ----------
        GameObject resumoBar = GetOrCreate(canvas, "ResumoBar", typeof(Image));
        resumoBar.transform.SetSiblingIndex(5);
        SetAnchorsFromImg(resumoBar.GetComponent<RectTransform>(), 32, 688, 212, 376);
        Image resumoBarImg = resumoBar.GetComponent<Image>();
        resumoBarImg.color = BlueSummary;
        ApplySprite(resumoBarImg, "card-rounded");

        // Ícone + número + "Alunos" (esquerda)
        GameObject alunosIcone = GetOrCreate(resumoBar.transform, "AlunosIcone", typeof(Image));
        RectTransform alunosIconeRT = alunosIcone.GetComponent<RectTransform>();
        alunosIconeRT.anchorMin = new Vector2(0f, 0.5f);
        alunosIconeRT.anchorMax = new Vector2(0f, 0.5f);
        alunosIconeRT.pivot = new Vector2(0f, 0.5f);
        alunosIconeRT.sizeDelta = new Vector2(48f, 48f);
        alunosIconeRT.anchoredPosition = new Vector2(48f, 20f);
        Image alunosIconeImg = alunosIcone.GetComponent<Image>();
        ApplySprite(alunosIconeImg, "icon-alunos");
        alunosIconeImg.color = White;
        alunosIconeImg.type = Image.Type.Simple;

        GameObject totalAlunos = GetOrCreate(resumoBar.transform, "TotalAlunosText", typeof(TextMeshProUGUI));
        RectTransform totalAlunosRT = totalAlunos.GetComponent<RectTransform>();
        totalAlunosRT.anchorMin = new Vector2(0f, 0.5f);
        totalAlunosRT.anchorMax = new Vector2(0f, 0.5f);
        totalAlunosRT.pivot = new Vector2(0f, 0.5f);
        totalAlunosRT.sizeDelta = new Vector2(100f, 44f);
        totalAlunosRT.anchoredPosition = new Vector2(112f, 20f);
        TMP_Text totalAlunosTxt = totalAlunos.GetComponent<TMP_Text>();
        totalAlunosTxt.text = "30";
        totalAlunosTxt.color = White;
        totalAlunosTxt.fontStyle = FontStyles.Bold;
        totalAlunosTxt.fontSize = 36;
        totalAlunosTxt.alignment = TextAlignmentOptions.MidlineLeft;

        GameObject labelAlunos = GetOrCreate(resumoBar.transform, "LabelAlunos", typeof(TextMeshProUGUI));
        RectTransform labelAlunosRT = labelAlunos.GetComponent<RectTransform>();
        labelAlunosRT.anchorMin = new Vector2(0f, 0.5f);
        labelAlunosRT.anchorMax = new Vector2(0f, 0.5f);
        labelAlunosRT.pivot = new Vector2(0f, 0.5f);
        labelAlunosRT.sizeDelta = new Vector2(140f, 32f);
        labelAlunosRT.anchoredPosition = new Vector2(48f, -22f);
        TMP_Text labelAlunosTxt = labelAlunos.GetComponent<TMP_Text>();
        labelAlunosTxt.text = "Alunos";
        labelAlunosTxt.color = White;
        labelAlunosTxt.fontSize = 24;
        labelAlunosTxt.alignment = TextAlignmentOptions.MidlineLeft;

        // Linha divisória vertical
        GameObject linhaDiv = GetOrCreate(resumoBar.transform, "LinhaDivisoria", typeof(Image));
        RectTransform linhaDivRT = linhaDiv.GetComponent<RectTransform>();
        linhaDivRT.anchorMin = new Vector2(0.5f, 0.2f);
        linhaDivRT.anchorMax = new Vector2(0.5f, 0.8f);
        linhaDivRT.sizeDelta = new Vector2(2f, 0f);
        linhaDivRT.anchoredPosition = Vector2.zero;
        linhaDiv.GetComponent<Image>().color = new Color(1, 1, 1, 0.4f);

        // Anel de progresso + "Média" (direita)
        GameObject anelBg = GetOrCreate(resumoBar.transform, "ProgressRingBg", typeof(Image));
        RectTransform anelBgRT = anelBg.GetComponent<RectTransform>();
        anelBgRT.anchorMin = new Vector2(0.55f, 0.5f);
        anelBgRT.anchorMax = new Vector2(0.55f, 0.5f);
        anelBgRT.pivot = new Vector2(0f, 0.5f);
        anelBgRT.sizeDelta = new Vector2(70f, 70f);
        anelBgRT.anchoredPosition = new Vector2(0f, 0f);
        Image anelBgImg = anelBg.GetComponent<Image>();
        ApplySprite(anelBgImg, "progress-ring-bg");
        anelBgImg.color = White;
        anelBgImg.type = Image.Type.Simple;

        GameObject anelFill = GetOrCreate(resumoBar.transform, "ProgressRingFill", typeof(Image));
        RectTransform anelFillRT = anelFill.GetComponent<RectTransform>();
        anelFillRT.anchorMin = anelBgRT.anchorMin;
        anelFillRT.anchorMax = anelBgRT.anchorMax;
        anelFillRT.pivot = anelBgRT.pivot;
        anelFillRT.sizeDelta = anelBgRT.sizeDelta;
        anelFillRT.anchoredPosition = anelBgRT.anchoredPosition;
        Image anelFillImg = anelFill.GetComponent<Image>();
        anelFillImg.type = Image.Type.Filled;
        anelFillImg.fillMethod = Image.FillMethod.Radial360;
        ApplySprite(anelFillImg, "progress-ring-green"); // valor inicial de preview — AdminManager.cs troca em tempo real

        GameObject mediaTextGO = GetOrCreate(resumoBar.transform, "MediaText", typeof(TextMeshProUGUI));
        RectTransform mediaRT = mediaTextGO.GetComponent<RectTransform>();
        mediaRT.anchorMin = new Vector2(0.55f, 0.5f);
        mediaRT.anchorMax = new Vector2(0.55f, 0.5f);
        mediaRT.pivot = new Vector2(0f, 0.5f);
        mediaRT.sizeDelta = new Vector2(200f, 44f);
        mediaRT.anchoredPosition = new Vector2(90f, 20f);
        TMP_Text mediaTxt = mediaTextGO.GetComponent<TMP_Text>();
        mediaTxt.text = "3,8 de 5";
        mediaTxt.color = White;
        mediaTxt.fontStyle = FontStyles.Bold;
        mediaTxt.fontSize = 32;
        mediaTxt.alignment = TextAlignmentOptions.MidlineLeft;

        GameObject labelMedia = GetOrCreate(resumoBar.transform, "LabelMedia", typeof(TextMeshProUGUI));
        RectTransform labelMediaRT = labelMedia.GetComponent<RectTransform>();
        labelMediaRT.anchorMin = new Vector2(0.55f, 0.5f);
        labelMediaRT.anchorMax = new Vector2(0.55f, 0.5f);
        labelMediaRT.pivot = new Vector2(0f, 0.5f);
        labelMediaRT.sizeDelta = new Vector2(140f, 32f);
        labelMediaRT.anchoredPosition = new Vector2(90f, -22f);
        TMP_Text labelMediaTxt = labelMedia.GetComponent<TMP_Text>();
        labelMediaTxt.text = "Média";
        labelMediaTxt.color = White;
        labelMediaTxt.fontSize = 24;
        labelMediaTxt.alignment = TextAlignmentOptions.MidlineLeft;

        // ---------- 4. Card branco ----------
        GameObject card = GetOrCreate(canvas, "Card", typeof(Image));
        card.transform.SetSiblingIndex(6);
        RectTransform cardRT = card.GetComponent<RectTransform>();
        SetAnchors(cardRT, 0.0444f, 1f - CardBottomImg / ScreenH, 0.9556f, 1f - CardTopImg / ScreenH);
        cardRT.offsetMin = new Vector2(0f, -107f); // um pouco mais alto que o cálculo original
        cardRT.offsetMax = Vector2.zero;
        Image cardImg = card.GetComponent<Image>();
        cardImg.color = White;
        ApplySprite(cardImg, "card-rounded");

        // Busca profunda (não só direto no Canvas) — importante pra achar certo mesmo
        // depois que esses painéis já foram aninhados fundo em execuções anteriores
        Transform painelAlunosT = FindDeepChild(canvas, "PainelAlunos");
        Transform painelGraficoT = FindDeepChild(canvas, "PainelGrafico");
        Transform painelTurmasT = FindDeepChild(canvas, "PainelTurmas");
        if (painelAlunosT != null) painelAlunosT.SetParent(card.transform, true);
        if (painelGraficoT != null) painelGraficoT.SetParent(card.transform, true);
        if (painelTurmasT != null) painelTurmasT.SetParent(card.transform, true);

        // O PainelAlunos passa a preencher o card inteiro, e ganha um Layout Group de
        // verdade — assim o ScrollView fica "preso" automaticamente no espaço que sobra,
        // em vez de posição calculada na mão (frágil e difícil de ajustar).
        GameObject painelAlunos = painelAlunosT != null ? painelAlunosT.gameObject
            : GetOrCreate(card.transform, "PainelAlunos", typeof(RectTransform));
        RectTransform painelAlunosRT = painelAlunos.GetComponent<RectTransform>();
        Stretch(painelAlunosRT);

        // Sobra do PainelAlunos original — tinha um HorizontalLayoutGroup que brigava
        // com o VerticalLayoutGroup novo, corrompendo o tamanho de tudo dentro dele
        HorizontalLayoutGroup painelHLayoutAntigo = painelAlunos.GetComponent<HorizontalLayoutGroup>();
        if (painelHLayoutAntigo != null) Object.DestroyImmediate(painelHLayoutAntigo);

        // Sobra de antes da reorganização: TituloAlunosText/ResetarTudoRow/TabelaHeader
        // ficavam direto no Card — agora vivem dentro do PainelAlunos. Apaga a versão
        // antiga (direto no Card) se ainda existir, pra não ficar duplicado.
        string[] duplicadosAntigos = { "TituloAlunosText", "ResetarTudoRow", "TabelaHeader" };
        foreach (string nomeDup in duplicadosAntigos)
        {
            Transform dupT = card.transform.Find(nomeDup);
            if (dupT != null) Object.DestroyImmediate(dupT.gameObject);
        }

        VerticalLayoutGroup painelLayout = painelAlunos.GetComponent<VerticalLayoutGroup>();
        if (painelLayout == null) painelLayout = painelAlunos.AddComponent<VerticalLayoutGroup>();
        painelLayout.padding = new RectOffset(64, 64, 60, 20);
        painelLayout.spacing = 20;
        painelLayout.childControlWidth = true;
        painelLayout.childControlHeight = true;
        painelLayout.childForceExpandWidth = true;
        painelLayout.childForceExpandHeight = false;

        // ---------- 5. Título "Todos os alunos" + "Resetar tudo" (uma linha, altura fixa) ----------
        GameObject cabecalhoRow = GetOrCreate(painelAlunos.transform, "CabecalhoRow", typeof(RectTransform));
        cabecalhoRow.transform.SetSiblingIndex(0);
        LayoutElement cabecalhoLE = cabecalhoRow.GetComponent<LayoutElement>();
        if (cabecalhoLE == null) cabecalhoLE = cabecalhoRow.AddComponent<LayoutElement>();
        cabecalhoLE.preferredHeight = 60f;
        cabecalhoLE.minHeight = 60f;

        Transform tituloAlunosOld = cabecalhoRow.transform.Find("TituloAlunosText");
        GameObject tituloAlunos = tituloAlunosOld != null ? tituloAlunosOld.gameObject
            : GetOrCreate(cabecalhoRow.transform, "TituloAlunosText", typeof(TextMeshProUGUI));
        RectTransform tituloAlunosRT = tituloAlunos.GetComponent<RectTransform>();
        tituloAlunosRT.anchorMin = new Vector2(0f, 0f);
        tituloAlunosRT.anchorMax = new Vector2(0.6f, 1f);
        tituloAlunosRT.offsetMin = Vector2.zero;
        tituloAlunosRT.offsetMax = Vector2.zero;
        TMP_Text tituloAlunosTxt = tituloAlunos.GetComponent<TMP_Text>();
        tituloAlunosTxt.text = "Todos os alunos";
        tituloAlunosTxt.color = TextDark;
        tituloAlunosTxt.fontStyle = FontStyles.Bold;
        tituloAlunosTxt.fontSize = 36;
        tituloAlunosTxt.alignment = TextAlignmentOptions.MidlineLeft;

        Transform resetarTudoOld = cabecalhoRow.transform.Find("ResetarTudoRow");
        GameObject resetarTudoRow = resetarTudoOld != null ? resetarTudoOld.gameObject
            : GetOrCreate(cabecalhoRow.transform, "ResetarTudoRow", typeof(Button), typeof(HorizontalLayoutGroup));
        RectTransform resetarTudoRowRT = resetarTudoRow.GetComponent<RectTransform>();
        resetarTudoRowRT.anchorMin = new Vector2(0.6f, 0f);
        resetarTudoRowRT.anchorMax = new Vector2(1f, 1f);
        resetarTudoRowRT.offsetMin = Vector2.zero;
        resetarTudoRowRT.offsetMax = Vector2.zero;
        HorizontalLayoutGroup rtLayout = resetarTudoRow.GetComponent<HorizontalLayoutGroup>();
        rtLayout.childAlignment = TextAnchor.MiddleRight;
        rtLayout.spacing = 8;
        rtLayout.childControlWidth = true;
        rtLayout.childControlHeight = true;
        rtLayout.childForceExpandWidth = false;
        rtLayout.childForceExpandHeight = false;
        Image resetarTudoImg = resetarTudoRow.GetComponent<Image>();
        if (resetarTudoImg != null) resetarTudoImg.color = new Color(0, 0, 0, 0);

        GameObject resetarTudoIcone = GetOrCreate(resetarTudoRow.transform, "Icone", typeof(Image));
        Image resetarTudoIconeImg = resetarTudoIcone.GetComponent<Image>();
        ApplySprite(resetarTudoIconeImg, "icon-reset");
        resetarTudoIconeImg.color = TextGray;
        LayoutElement resetarTudoIconeLE = resetarTudoIcone.GetComponent<LayoutElement>();
        if (resetarTudoIconeLE == null) resetarTudoIconeLE = resetarTudoIcone.AddComponent<LayoutElement>();
        resetarTudoIconeLE.preferredWidth = 26f;
        resetarTudoIconeLE.preferredHeight = 26f;

        GameObject resetarTudoTexto = GetOrCreate(resetarTudoRow.transform, "Texto", typeof(TextMeshProUGUI));
        TMP_Text resetarTudoTxt = resetarTudoTexto.GetComponent<TMP_Text>();
        resetarTudoTxt.text = "Resetar tudo";
        resetarTudoTxt.color = TextGray;
        resetarTudoTxt.fontSize = 24;

        // ---------- 6. Cabeçalho da tabela (#, Usuário, Pontuação, Combo, Resetar) — altura fixa ----------
        GameObject tabelaHeader = GetOrCreate(painelAlunos.transform, "TabelaHeader", typeof(RectTransform));
        tabelaHeader.transform.SetSiblingIndex(1);
        LayoutElement tabelaHeaderLE = tabelaHeader.GetComponent<LayoutElement>();
        if (tabelaHeaderLE == null) tabelaHeaderLE = tabelaHeader.AddComponent<LayoutElement>();
        tabelaHeaderLE.preferredHeight = 44f;
        tabelaHeaderLE.minHeight = 44f;

        CriarColunaHeader(tabelaHeader.transform, "#", 0, 60);
        CriarColunaHeader(tabelaHeader.transform, "Usuário", 90, 300);
        CriarColunaHeader(tabelaHeader.transform, "Pontuação", 330, 430);
        CriarColunaHeader(tabelaHeader.transform, "Combo", 450, 530);
        CriarColunaHeader(tabelaHeader.transform, "Resetar", 548, 592);

        GameObject linhaDivisoria = GetOrCreate(tabelaHeader.transform, "Linha", typeof(Image));
        RectTransform linhaRT = linhaDivisoria.GetComponent<RectTransform>();
        linhaRT.anchorMin = new Vector2(0f, 0f);
        linhaRT.anchorMax = new Vector2(1f, 0f);
        linhaRT.pivot = new Vector2(0.5f, 0f);
        linhaRT.sizeDelta = new Vector2(0f, 1.5f);
        linhaRT.anchoredPosition = Vector2.zero;
        linhaDivisoria.GetComponent<Image>().color = new Color(0, 0, 0, 0.12f);

        // ---------- 7. ScrollView de alunos — preenche todo o espaço que sobra no Layout Group ----------
        Transform scrollT = FindDeepChild(painelAlunos.transform, "AlunosScrollView");
        if (scrollT != null)
        {
            scrollT.SetParent(painelAlunos.transform, true);
            scrollT.SetSiblingIndex(2);
            LayoutElement scrollLE = scrollT.GetComponent<LayoutElement>();
            if (scrollLE == null) scrollLE = scrollT.gameObject.AddComponent<LayoutElement>();
            scrollLE.flexibleHeight = 1f; // ocupa todo o resto do espaço vertical do painel
            scrollLE.minHeight = 100f;

            ScrollRect scrollRect = scrollT.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
                scrollRect.movementType = ScrollRect.MovementType.Elastic;
            }
        }

        // ---------- 7.6 Painel de Turmas — envolvido por um ScrollView "de fora", do
        // tamanho do card inteiro. Os dois scrolls internos (lista de turmas e ranking
        // da turma) continuam existindo do jeito que estão, só que agora com altura FIXA
        // (não mais "esticando sozinhos") — assim não brigam entre si por espaço, e se o
        // conteúdo todo passar do tamanho do card, esse scroll de fora rola a página. ----------
        GameObject outerScroll = GetOrCreate(card.transform, "PainelTurmasOuterScroll",
            typeof(ScrollRect), typeof(Image));
        RectTransform outerScrollRT = outerScroll.GetComponent<RectTransform>();
        Stretch(outerScrollRT);
        Image outerScrollImg = outerScroll.GetComponent<Image>();
        outerScrollImg.color = new Color(0, 0, 0, 0); // só precisa existir pra dar máscara de raycast, invisível

        GameObject outerViewport = GetOrCreate(outerScroll.transform, "Viewport", typeof(RectMask2D), typeof(Image));
        RectTransform outerViewportRT = outerViewport.GetComponent<RectTransform>();
        Stretch(outerViewportRT);
        Image outerViewportImg = outerViewport.GetComponent<Image>();
        outerViewportImg.color = new Color(1, 1, 1, 0.01f); // quase invisível, só pra receber o mask

        GameObject painelTurmas = painelTurmasT != null ? painelTurmasT.gameObject
            : GetOrCreate(outerViewport.transform, "PainelTurmas", typeof(RectTransform));
        painelTurmas.transform.SetParent(outerViewport.transform, true); // garante que fica dentro do Viewport
        RectTransform painelTurmasRT = painelTurmas.GetComponent<RectTransform>();
        painelTurmasRT.anchorMin = new Vector2(0f, 1f);
        painelTurmasRT.anchorMax = new Vector2(1f, 1f);
        painelTurmasRT.pivot = new Vector2(0.5f, 1f);
        painelTurmasRT.offsetMin = new Vector2(0f, painelTurmasRT.offsetMin.y);
        painelTurmasRT.offsetMax = new Vector2(0f, painelTurmasRT.offsetMax.y);
        painelTurmasRT.anchoredPosition = Vector2.zero;

        ContentSizeFitter painelTurmasFitter = painelTurmas.GetComponent<ContentSizeFitter>();
        if (painelTurmasFitter == null) painelTurmasFitter = painelTurmas.AddComponent<ContentSizeFitter>();
        painelTurmasFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect outerScrollRect = outerScroll.GetComponent<ScrollRect>();
        outerScrollRect.viewport = outerViewportRT;
        outerScrollRect.content = painelTurmasRT;
        outerScrollRect.horizontal = false;
        outerScrollRect.vertical = true;
        outerScrollRect.movementType = ScrollRect.MovementType.Elastic;
        outerScrollRect.verticalNormalizedPosition = 1f;

        HorizontalLayoutGroup painelTurmasHAntigo = painelTurmas.GetComponent<HorizontalLayoutGroup>();
        if (painelTurmasHAntigo != null) Object.DestroyImmediate(painelTurmasHAntigo);

        VerticalLayoutGroup painelTurmasLayout = painelTurmas.GetComponent<VerticalLayoutGroup>();
        if (painelTurmasLayout == null) painelTurmasLayout = painelTurmas.AddComponent<VerticalLayoutGroup>();
        painelTurmasLayout.padding = new RectOffset(64, 64, 60, 20);
        painelTurmasLayout.spacing = 20;
        painelTurmasLayout.childControlWidth = true;
        painelTurmasLayout.childControlHeight = true;
        painelTurmasLayout.childForceExpandWidth = true;
        painelTurmasLayout.childForceExpandHeight = false;

        // Sobra de execuções antigas dentro do card, direto — apaga se existir
        string[] duplicadosTurmas = { "TituloTurmasText", "FileiraCriar", "TabelaHeaderTurmas" };
        foreach (string nomeDup in duplicadosTurmas)
        {
            Transform dupT = card.transform.Find(nomeDup);
            if (dupT != null) Object.DestroyImmediate(dupT.gameObject);
        }

        // "Todas as turmas" (título, linha fixa)
        Transform tituloTurmasOld = painelTurmas.transform.Find("TituloTurmasText");
        GameObject tituloTurmas = tituloTurmasOld != null ? tituloTurmasOld.gameObject
            : GetOrCreate(painelTurmas.transform, "TituloTurmasText", typeof(TextMeshProUGUI));
        tituloTurmas.transform.SetSiblingIndex(0);
        LayoutElement tituloTurmasLE = tituloTurmas.GetComponent<LayoutElement>();
        if (tituloTurmasLE == null) tituloTurmasLE = tituloTurmas.AddComponent<LayoutElement>();
        tituloTurmasLE.preferredHeight = 56f;
        TMP_Text tituloTurmasTxt = tituloTurmas.GetComponent<TMP_Text>();
        tituloTurmasTxt.text = "Todas as turmas";
        tituloTurmasTxt.color = TextDark;
        tituloTurmasTxt.fontStyle = FontStyles.Bold;
        tituloTurmasTxt.fontSize = 36;
        tituloTurmasTxt.alignment = TextAlignmentOptions.MidlineLeft;

        // Campo "Informe o nome da turma" + botão "Criar turma" (uma linha)
        GameObject fileiraCriar = GetOrCreate(painelTurmas.transform, "FileiraCriar", typeof(HorizontalLayoutGroup));
        fileiraCriar.transform.SetSiblingIndex(1);
        LayoutElement fileiraCriarLE = fileiraCriar.GetComponent<LayoutElement>();
        if (fileiraCriarLE == null) fileiraCriarLE = fileiraCriar.AddComponent<LayoutElement>();
        fileiraCriarLE.preferredHeight = 60f;
        fileiraCriarLE.minHeight = 60f;
        fileiraCriarLE.layoutPriority = 10; // garante que essa altura fixa vence qualquer
                                             // cálculo automático do HorizontalLayoutGroup
        fileiraCriarLE.minHeight = 60f;
        // Prioridade mais alta que o Horizontal Layout Group da própria fileira —
        // sem isso, o cálculo automático "ganha" e ignora esse valor manual
        fileiraCriarLE.layoutPriority = 2;
        HorizontalLayoutGroup fcLayout = fileiraCriar.GetComponent<HorizontalLayoutGroup>();
        fcLayout.spacing = 16;
        fcLayout.childAlignment = TextAnchor.MiddleLeft;
        fcLayout.childControlWidth = true;
        fcLayout.childControlHeight = false; // desligado de propósito — impede a fileira de
        fcLayout.childForceExpandWidth = false;
        fcLayout.childForceExpandHeight = false;
        // "puxar" uma altura grande de dentro dos filhos; a altura de cada filho agora é
        // fixada direto no RectTransform deles (mais abaixo), sem depender desse cálculo

        Transform inputAntigoT = FindDeepChild(painelTurmas.transform, "NovaTurmaInput");
        GameObject inputTurmaGO = inputAntigoT != null ? inputAntigoT.gameObject
            : GetOrCreate(fileiraCriar.transform, "NovaTurmaInput", typeof(Image));
        inputTurmaGO.transform.SetParent(fileiraCriar.transform, true);
        inputTurmaGO.transform.SetSiblingIndex(0);

        // Limpa QUALQUER filho antigo (placeholder/texto de versão anterior) — vamos
        // recriar a estrutura de texto do zero, sem herdar sobra
        foreach (Transform filhoAntigo in new System.Collections.Generic.List<Transform>(
            System.Linq.Enumerable.Cast<Transform>(inputTurmaGO.transform)))
        {
            Object.DestroyImmediate(filhoAntigo.gameObject);
        }

        LayoutElement inputTurmaLE = inputTurmaGO.GetComponent<LayoutElement>();
        if (inputTurmaLE == null) inputTurmaLE = inputTurmaGO.AddComponent<LayoutElement>();
        inputTurmaLE.flexibleWidth = 1f;
        inputTurmaLE.preferredHeight = 60f;
        inputTurmaLE.minHeight = 60f;
        RectTransform inputTurmaRT = inputTurmaGO.GetComponent<RectTransform>();
        inputTurmaRT.sizeDelta = new Vector2(inputTurmaRT.sizeDelta.x, 60f); // força de verdade, não só sugestão
        Image inputTurmaImg = inputTurmaGO.GetComponent<Image>();
        if (inputTurmaImg == null) inputTurmaImg = inputTurmaGO.AddComponent<Image>();
        bool temFundoInputTurma = ApplySprite(inputTurmaImg, "input-turma-bg");
        if (temFundoInputTurma) { inputTurmaImg.color = White; inputTurmaImg.type = Image.Type.Simple; }
        else
        {
            inputTurmaImg.color = SearchBarGray; // fallback enquanto a imagem não existe
            ApplySprite(inputTurmaImg, "input-rounded");
        }

        GameObject inputTurmaTextArea = GetOrCreate(inputTurmaGO.transform, "TextArea", typeof(RectMask2D));
        RectTransform inputTurmaTextAreaRT = inputTurmaTextArea.GetComponent<RectTransform>();
        inputTurmaTextAreaRT.anchorMin = Vector2.zero;
        inputTurmaTextAreaRT.anchorMax = Vector2.one;
        inputTurmaTextAreaRT.offsetMin = new Vector2(24f, 0f);
        inputTurmaTextAreaRT.offsetMax = new Vector2(-16f, 0f);

        GameObject inputTurmaPlaceholder = GetOrCreate(inputTurmaTextArea.transform, "Placeholder", typeof(TextMeshProUGUI));
        Stretch(inputTurmaPlaceholder.GetComponent<RectTransform>());
        TMP_Text inputTurmaPhTxt = inputTurmaPlaceholder.GetComponent<TMP_Text>();
        inputTurmaPhTxt.text = "Informe o nome da turma";
        inputTurmaPhTxt.color = TextGray;
        inputTurmaPhTxt.fontSize = 26;
        inputTurmaPhTxt.alignment = TextAlignmentOptions.MidlineLeft;

        GameObject inputTurmaText = GetOrCreate(inputTurmaTextArea.transform, "Text", typeof(TextMeshProUGUI));
        Stretch(inputTurmaText.GetComponent<RectTransform>());
        TMP_Text inputTurmaTextTxt = inputTurmaText.GetComponent<TMP_Text>();
        inputTurmaTextTxt.color = TextDark;
        inputTurmaTextTxt.fontSize = 26;
        inputTurmaTextTxt.alignment = TextAlignmentOptions.MidlineLeft;

        TMP_InputField novaTurmaInputField = inputTurmaGO.GetComponent<TMP_InputField>();
        if (novaTurmaInputField == null) novaTurmaInputField = inputTurmaGO.AddComponent<TMP_InputField>();
        novaTurmaInputField.textViewport = inputTurmaTextAreaRT;
        novaTurmaInputField.textComponent = inputTurmaTextTxt;
        novaTurmaInputField.placeholder = inputTurmaPhTxt;
        novaTurmaInputField.text = "";
        EditorUtility.SetDirty(novaTurmaInputField);
        novaTurmaInputField.enabled = false;
        novaTurmaInputField.enabled = true;

        Transform botaoCriarAntigoT = FindDeepChild(painelTurmas.transform, "BotaoCriarTurma");
        GameObject botaoCriarGO = botaoCriarAntigoT != null ? botaoCriarAntigoT.gameObject
            : GetOrCreate(fileiraCriar.transform, "BotaoCriarTurma", typeof(Button), typeof(Image));
        botaoCriarGO.transform.SetParent(fileiraCriar.transform, true);
        botaoCriarGO.transform.SetSiblingIndex(1);

        // Limpa QUALQUER filho antigo (ícone/texto de versão anterior) — mesmo motivo
        // do input: esse botão já existia no projeto original, com conteúdo próprio
        foreach (Transform filhoAntigo in new System.Collections.Generic.List<Transform>(
            System.Linq.Enumerable.Cast<Transform>(botaoCriarGO.transform)))
        {
            Object.DestroyImmediate(filhoAntigo.gameObject);
        }

        LayoutElement botaoCriarLE = botaoCriarGO.GetComponent<LayoutElement>();
        if (botaoCriarLE == null) botaoCriarLE = botaoCriarGO.AddComponent<LayoutElement>();
        botaoCriarLE.preferredWidth = 220f;
        botaoCriarLE.preferredHeight = 60f;
        botaoCriarLE.minHeight = 60f;
        RectTransform botaoCriarRT = botaoCriarGO.GetComponent<RectTransform>();
        botaoCriarRT.sizeDelta = new Vector2(botaoCriarRT.sizeDelta.x, 60f); // força de verdade, não só sugestão
        Image botaoCriarImg = botaoCriarGO.GetComponent<Image>();
        botaoCriarImg.sprite = null; // limpa qualquer sprite/ícone quebrado de antes
        bool temFundoCriarTurma = ApplySprite(botaoCriarImg, "button-criar-turma");
        botaoCriarImg.color = White;
        if (temFundoCriarTurma) botaoCriarImg.type = Image.Type.Simple;
        else botaoCriarImg.color = new Color32(0xFF, 0xF0, 0xC1, 0xFF); // sem sprite ainda — só a cor, sem trocar de forma
        GameObject botaoCriarTexto = GetOrCreate(botaoCriarGO.transform, "Texto", typeof(TextMeshProUGUI));
        TMP_Text botaoCriarTxt = botaoCriarTexto.GetComponent<TMP_Text>();
        Stretch(botaoCriarTxt.GetComponent<RectTransform>());
        botaoCriarTxt.text = "Criar turma";
        botaoCriarTxt.color = TextDark;
        botaoCriarTxt.fontStyle = FontStyles.Bold;
        botaoCriarTxt.fontSize = 26;
        botaoCriarTxt.alignment = TextAlignmentOptions.Center;

        // Cabeçalho da tabela de turmas (Nome da turma | Ações)
        GameObject tabelaHeaderTurmas = GetOrCreate(painelTurmas.transform, "TabelaHeaderTurmas", typeof(RectTransform));
        tabelaHeaderTurmas.transform.SetSiblingIndex(2);
        LayoutElement tabelaHeaderTurmasLE = tabelaHeaderTurmas.GetComponent<LayoutElement>();
        if (tabelaHeaderTurmasLE == null) tabelaHeaderTurmasLE = tabelaHeaderTurmas.AddComponent<LayoutElement>();
        tabelaHeaderTurmasLE.preferredHeight = 40f;
        CriarColunaHeader(tabelaHeaderTurmas.transform, "Nome da turma", 0, 300);
        CriarColunaHeader(tabelaHeaderTurmas.transform, "Ações", 480, 592);

        // ScrollView das turmas — sempre visível, preenche espaço flexível
        Transform turmasScrollT = FindDeepChild(painelTurmas.transform, "TurmasScrollView");
        if (turmasScrollT != null)
        {
            turmasScrollT.SetParent(painelTurmas.transform, true);
            turmasScrollT.SetSiblingIndex(3);
            LayoutElement turmasScrollLE = turmasScrollT.GetComponent<LayoutElement>();
            if (turmasScrollLE == null) turmasScrollLE = turmasScrollT.gameObject.AddComponent<LayoutElement>();
            turmasScrollLE.preferredHeight = 200f;
            turmasScrollLE.minHeight = 200f;

            ScrollRect turmasScrollRect = turmasScrollT.GetComponent<ScrollRect>();
            if (turmasScrollRect != null)
            {
                turmasScrollRect.verticalNormalizedPosition = 1f;
                turmasScrollRect.movementType = ScrollRect.MovementType.Elastic;
            }
        }

        // "Ranking da Turma X" — título, nasce DESATIVADO (só liga ao clicar em "Ver ranking")
        Transform turmaAtualT = FindDeepChild(painelTurmas.transform, "TurmaAtualText");
        GameObject turmaAtualGO = turmaAtualT != null ? turmaAtualT.gameObject
            : GetOrCreate(painelTurmas.transform, "TurmaAtualText", typeof(TextMeshProUGUI));
        turmaAtualGO.transform.SetParent(painelTurmas.transform, true);
        turmaAtualGO.transform.SetSiblingIndex(4);
        LayoutElement turmaAtualLE = turmaAtualGO.GetComponent<LayoutElement>();
        if (turmaAtualLE == null) turmaAtualLE = turmaAtualGO.AddComponent<LayoutElement>();
        turmaAtualLE.preferredHeight = 56f;
        TMP_Text turmaAtualTxt = turmaAtualGO.GetComponent<TMP_Text>();
        turmaAtualTxt.color = TextDark;
        turmaAtualTxt.fontStyle = FontStyles.Bold;
        turmaAtualTxt.fontSize = 32;
        turmaAtualTxt.alignment = TextAlignmentOptions.MidlineLeft;
        turmaAtualGO.SetActive(false); // AdminManager.cs ativa quando clicar em "Ver ranking"

        // Ranking da turma — SEM scroll próprio (Opção B): a lista fica direto no fluxo
        // do painel geral, junto com tudo o resto, evitando "scroll dentro de scroll".
        // Pega só o Content de dentro do ScrollView antigo, joga fora o resto (Viewport,
        // Scrollbar etc.) que não são mais necessários.
        GameObject rankingTurmaContentGO = null;
        Transform rankingTurmaScrollAntigoT = FindDeepChild(painelTurmas.transform, "RankingTurmaScrollView");
        if (rankingTurmaScrollAntigoT != null)
        {
            Transform contentAntigoT = FindDeepChild(rankingTurmaScrollAntigoT, "Content");
            if (contentAntigoT != null)
            {
                contentAntigoT.SetParent(painelTurmas.transform, true);
                rankingTurmaContentGO = contentAntigoT.gameObject;
            }
            // O resto do ScrollView antigo (Viewport, Scrollbar, o próprio ScrollRect)
            // não serve mais pra nada — apaga
            Object.DestroyImmediate(rankingTurmaScrollAntigoT.gameObject);
        }
        // Se por algum motivo não achou o Content antigo (primeira vez rodando já nesse
        // formato novo), cria do zero
        if (rankingTurmaContentGO == null)
        {
            rankingTurmaContentGO = GetOrCreate(painelTurmas.transform, "RankingTurmaContent", typeof(RectTransform));
        }

        rankingTurmaContentGO.transform.SetSiblingIndex(5);
        VerticalLayoutGroup rankingContentLayout = rankingTurmaContentGO.GetComponent<VerticalLayoutGroup>();
        if (rankingContentLayout == null) rankingContentLayout = rankingTurmaContentGO.AddComponent<VerticalLayoutGroup>();
        rankingContentLayout.spacing = 12;
        rankingContentLayout.childControlWidth = true;
        rankingContentLayout.childControlHeight = true;
        rankingContentLayout.childForceExpandWidth = true;
        rankingContentLayout.childForceExpandHeight = false;

        ContentSizeFitter rankingContentFitter = rankingTurmaContentGO.GetComponent<ContentSizeFitter>();
        if (rankingContentFitter == null) rankingContentFitter = rankingTurmaContentGO.AddComponent<ContentSizeFitter>();
        rankingContentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Cabeçalho de colunas do ranking da turma (# | Usuário | Pontuação | Combo | Resetar)
        // — mesma estrutura do painel de Alunos. Nasce escondido, aparece só com o ranking.
        GameObject tabelaHeaderRankingTurma = GetOrCreate(painelTurmas.transform, "TabelaHeaderRankingTurma", typeof(RectTransform));
        tabelaHeaderRankingTurma.transform.SetSiblingIndex(5); // logo antes do content da lista
        LayoutElement tabelaHeaderRankingLE = tabelaHeaderRankingTurma.GetComponent<LayoutElement>();
        if (tabelaHeaderRankingLE == null) tabelaHeaderRankingLE = tabelaHeaderRankingTurma.AddComponent<LayoutElement>();
        tabelaHeaderRankingLE.preferredHeight = 44f;
        tabelaHeaderRankingLE.minHeight = 44f;

        // Limpa colunas antigas (se já existiam de uma execução anterior) antes de recriar
        foreach (Transform filhoAntigo in new System.Collections.Generic.List<Transform>(
            System.Linq.Enumerable.Cast<Transform>(tabelaHeaderRankingTurma.transform)))
        {
            Object.DestroyImmediate(filhoAntigo.gameObject);
        }
        CriarColunaHeader(tabelaHeaderRankingTurma.transform, "#", 0, 60);
        CriarColunaHeader(tabelaHeaderRankingTurma.transform, "Usuário", 90, 300);
        CriarColunaHeader(tabelaHeaderRankingTurma.transform, "Pontuação", 330, 430);
        CriarColunaHeader(tabelaHeaderRankingTurma.transform, "Combo", 450, 530);
        CriarColunaHeader(tabelaHeaderRankingTurma.transform, "Resetar", 548, 592);
        tabelaHeaderRankingTurma.SetActive(false); // AdminManager.cs ativa quando clicar em "Ver ranking"

        rankingTurmaContentGO.transform.SetSiblingIndex(6); // logo depois do cabeçalho novo
        rankingTurmaContentGO.SetActive(false); // AdminManager.cs ativa quando clicar em "Ver ranking"

        // ---------- 7.7 Painel de Gráficos ----------
        if (painelGraficoT != null)
        {
            GameObject painelGrafico = painelGraficoT.gameObject;
            RectTransform painelGraficoRT = painelGrafico.GetComponent<RectTransform>();
            Stretch(painelGraficoRT);

            HorizontalLayoutGroup painelGraficoHAntigo = painelGrafico.GetComponent<HorizontalLayoutGroup>();
            if (painelGraficoHAntigo != null) Object.DestroyImmediate(painelGraficoHAntigo);

            VerticalLayoutGroup painelGraficoLayout = painelGrafico.GetComponent<VerticalLayoutGroup>();
            if (painelGraficoLayout == null) painelGraficoLayout = painelGrafico.AddComponent<VerticalLayoutGroup>();
            painelGraficoLayout.padding = new RectOffset(64, 64, 60, 20);
            painelGraficoLayout.spacing = 24;
            painelGraficoLayout.childControlWidth = true;
            painelGraficoLayout.childControlHeight = true;
            painelGraficoLayout.childForceExpandWidth = true;
            painelGraficoLayout.childForceExpandHeight = false;

            // "Total cadastrados"/"Completaram" já aparece coberto pela barra de resumo
            // (30 Alunos) fora do painel — esconde esse texto duplicado
            Transform valoresTextT = painelGrafico.transform.Find("ValoresText");
            if (valoresTextT != null) valoresTextT.gameObject.SetActive(false);

            // "Gráfico geral" (título)
            GameObject tituloGrafico = GetOrCreate(painelGrafico.transform, "TituloGraficoText", typeof(TextMeshProUGUI));
            tituloGrafico.transform.SetSiblingIndex(0);
            LayoutElement tituloGraficoLE = tituloGrafico.GetComponent<LayoutElement>();
            if (tituloGraficoLE == null) tituloGraficoLE = tituloGrafico.AddComponent<LayoutElement>();
            tituloGraficoLE.preferredHeight = 56f;
            TMP_Text tituloGraficoTxt = tituloGrafico.GetComponent<TMP_Text>();
            tituloGraficoTxt.text = "Gráfico geral";
            tituloGraficoTxt.color = TextDark;
            tituloGraficoTxt.fontStyle = FontStyles.Bold;
            tituloGraficoTxt.fontSize = 36;
            tituloGraficoTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // GraficoScrollView — as 5 colunas lado a lado
            Transform graficoScrollT = FindDeepChild(painelGrafico.transform, "GraficoScrollView");
            Transform graficoContentT = graficoScrollT != null ? FindDeepChild(graficoScrollT, "Content") : null;
            if (graficoScrollT != null)
            {
                graficoScrollT.SetParent(painelGrafico.transform, true);
                graficoScrollT.SetSiblingIndex(1);
                LayoutElement graficoScrollLE = graficoScrollT.GetComponent<LayoutElement>();
                if (graficoScrollLE == null) graficoScrollLE = graficoScrollT.gameObject.AddComponent<LayoutElement>();
                graficoScrollLE.preferredHeight = 900f; // cresceu pra caber a barra de 720 + rótulos
                graficoScrollLE.minHeight = 800f;

                ScrollRect graficoScrollRect = graficoScrollT.GetComponent<ScrollRect>();
                if (graficoScrollRect != null)
                {
                    graficoScrollRect.horizontal = true;
                    graficoScrollRect.vertical = false;
                    graficoScrollRect.movementType = ScrollRect.MovementType.Elastic;
                }
            }

            if (graficoContentT != null)
            {
                // O Content em si nunca teve a própria âncora ajustada — estava herdando
                // uma configuração centralizada verticalmente de antes, o que empurrava
                // tudo (incluindo a linha de porcentual) pro meio do espaço disponível
                // em vez de ficar grudado no topo, logo abaixo do título.
                RectTransform graficoContentRT = graficoContentT.GetComponent<RectTransform>();
                graficoContentRT.anchorMin = new Vector2(0f, 1f);
                graficoContentRT.anchorMax = new Vector2(0f, 1f);
                graficoContentRT.pivot = new Vector2(0f, 1f);
                graficoContentRT.anchoredPosition = Vector2.zero;

                HorizontalLayoutGroup contentHLayout = graficoContentT.GetComponent<HorizontalLayoutGroup>();
                if (contentHLayout == null) contentHLayout = graficoContentT.gameObject.AddComponent<HorizontalLayoutGroup>();
                contentHLayout.spacing = 50;
                contentHLayout.padding = new RectOffset(0, 0, 0, 0);
                contentHLayout.childAlignment = TextAnchor.UpperCenter;
                contentHLayout.childControlWidth = true;
                contentHLayout.childControlHeight = true;
                contentHLayout.childForceExpandWidth = false;
                contentHLayout.childForceExpandHeight = true;

                ContentSizeFitter contentFitter = graficoContentT.GetComponent<ContentSizeFitter>();
                if (contentFitter == null) contentFitter = graficoContentT.gameObject.AddComponent<ContentSizeFitter>();
                contentFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

                for (int i = 1; i <= 5; i++)
                {
                    Transform grupoT = graficoContentT.Find("GrupoM" + i);
                    if (grupoT != null) EstilizarGrupoGrafico(grupoT, "Questão" + i);
                }
            }

            // Legenda
            GameObject legendaTitulo = GetOrCreate(painelGrafico.transform, "LegendaTitulo", typeof(TextMeshProUGUI));
            legendaTitulo.transform.SetSiblingIndex(2);
            LayoutElement legendaTituloLE = legendaTitulo.GetComponent<LayoutElement>();
            if (legendaTituloLE == null) legendaTituloLE = legendaTitulo.AddComponent<LayoutElement>();
            legendaTituloLE.preferredHeight = 36f;
            TMP_Text legendaTituloTxt = legendaTitulo.GetComponent<TMP_Text>();
            legendaTituloTxt.text = "Legenda";
            legendaTituloTxt.color = TextGray;
            legendaTituloTxt.fontSize = 24;
            legendaTituloTxt.alignment = TextAlignmentOptions.MidlineLeft;

            GameObject legendaRow = GetOrCreate(painelGrafico.transform, "LegendaRow", typeof(HorizontalLayoutGroup));
            legendaRow.transform.SetSiblingIndex(3);
            LayoutElement legendaRowLE = legendaRow.GetComponent<LayoutElement>();
            if (legendaRowLE == null) legendaRowLE = legendaRow.AddComponent<LayoutElement>();
            legendaRowLE.preferredHeight = 40f;
            HorizontalLayoutGroup legendaLayout = legendaRow.GetComponent<HorizontalLayoutGroup>();
            legendaLayout.spacing = 40;
            legendaLayout.childAlignment = TextAnchor.MiddleLeft;
            legendaLayout.childControlWidth = true;
            legendaLayout.childControlHeight = true;
            legendaLayout.childForceExpandWidth = false;
            legendaLayout.childForceExpandHeight = false;

            CriarItemLegenda(legendaRow.transform, "LegendaAcerto", ConcluidoIcon, "Média de respostas certas");
            CriarItemLegenda(legendaRow.transform, "LegendaErro", EmBreveIcon, "Média de respostas erradas");
        }

        // ---------- 8. Barra de navegação inferior — imagem pronta (nav-menu-prof.png) só
        // como fundo, com ícone+texto de cada aba desenhados por código por cima (maiores),
        // e um destaque atrás da aba ativa (Alunos) ----------
        GameObject navBar = GetOrCreate(canvas, "BottomNav", typeof(Image));
        RectTransform navRT = navBar.GetComponent<RectTransform>();
        navRT.anchorMin = new Vector2(0.5f, 0f);
        navRT.anchorMax = new Vector2(0.5f, 0f);
        navRT.pivot = new Vector2(0.5f, 0f);
        navRT.anchoredPosition = new Vector2(0f, 99f);
        navRT.sizeDelta = new Vector2(600f, 142f);
        Image navImg = navBar.GetComponent<Image>();
        navImg.color = White; // não tinge — mantém a cor original do arquivo
        navImg.type = Image.Type.Simple;
        navImg.preserveAspect = false;
        ApplySprite(navImg, "nav-menu-prof");

        // Destaque atrás da aba ativa — SÓ decorativo, sem filho nenhum (antes o botão
        // "Alunos" vivia dentro dele, e "viajava junto" quando o destaque se movia)
        GameObject tabActiveBg = GetOrCreate(navBar.transform, "TabActiveBg", typeof(Image));
        tabActiveBg.transform.SetAsFirstSibling(); // sempre atrás dos botões (decorativo)
        RectTransform tabActiveRT = tabActiveBg.GetComponent<RectTransform>();
        tabActiveRT.anchorMin = new Vector2(0f, 0.5f);
        tabActiveRT.anchorMax = new Vector2(0f, 0.5f);
        tabActiveRT.pivot = new Vector2(0f, 0.5f);
        tabActiveRT.sizeDelta = new Vector2(175f, 112f);
        tabActiveRT.anchoredPosition = new Vector2(18.5f, 0f);
        Image tabActiveImg = tabActiveBg.GetComponent<Image>();
        tabActiveImg.color = White;
        tabActiveImg.type = Image.Type.Simple;
        tabActiveImg.raycastTarget = false; // não pode interceptar clique dos botões
        ApplySprite(tabActiveImg, "tab-active-bg");

        // Sobra da versão anterior: o botão "Alunos" vivia DENTRO do destaque — apaga
        Transform botaoTabAntigo = tabActiveBg.transform.Find("BotaoTab");
        if (botaoTabAntigo != null) Object.DestroyImmediate(botaoTabAntigo.gameObject);

        // Botão "Alunos" agora é independente, igual Turmas e Gráficos
        GameObject tabAlunos = GetOrCreate(navBar.transform, "TabAlunos", typeof(Button), typeof(Image));
        RectTransform tabAlunosRT = tabAlunos.GetComponent<RectTransform>();
        tabAlunosRT.anchorMin = new Vector2(0f, 0f);
        tabAlunosRT.anchorMax = new Vector2(0.33f, 1f);
        tabAlunosRT.offsetMin = Vector2.zero;
        tabAlunosRT.offsetMax = Vector2.zero;
        Image tabAlunosImg = tabAlunos.GetComponent<Image>();
        if (tabAlunosImg != null) tabAlunosImg.color = new Color(0, 0, 0, 0);
        MontarConteudoAba(tabAlunos.transform, "icon-alunos", "Alunos");

        GameObject tabTurmas = GetOrCreate(navBar.transform, "TabTurmas", typeof(Button), typeof(Image));
        RectTransform tabTurmasRT = tabTurmas.GetComponent<RectTransform>();
        tabTurmasRT.anchorMin = new Vector2(0.33f, 0f);
        tabTurmasRT.anchorMax = new Vector2(0.66f, 1f);
        tabTurmasRT.offsetMin = Vector2.zero;
        tabTurmasRT.offsetMax = Vector2.zero;
        Image tabTurmasImg = tabTurmas.GetComponent<Image>();
        if (tabTurmasImg != null) tabTurmasImg.color = new Color(0, 0, 0, 0);
        MontarConteudoAba(tabTurmas.transform, "icon-turmas", "Turmas");

        GameObject tabGraficos = GetOrCreate(navBar.transform, "TabGraficos", typeof(Button), typeof(Image));
        RectTransform tabGraficosRT = tabGraficos.GetComponent<RectTransform>();
        tabGraficosRT.anchorMin = new Vector2(0.66f, 0f);
        tabGraficosRT.anchorMax = new Vector2(1f, 1f);
        tabGraficosRT.offsetMin = Vector2.zero;
        tabGraficosRT.offsetMax = Vector2.zero;
        Image tabGraficosImg = tabGraficos.GetComponent<Image>();
        if (tabGraficosImg != null) tabGraficosImg.color = new Color(0, 0, 0, 0);
        MontarConteudoAba(tabGraficos.transform, "icon-graficos", "Gráficos");

        // ---------- 8.5 Popup de confirmação de "Sair" (não existia nessa cena ainda) ----------
        GameObject popup = GetOrCreate(canvas, "PopupConfirmacao", typeof(Image));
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
        popupTxt.text = "Você será desconectado deste dispositivo. Deseja continuar?";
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

        popup.SetActive(false);

        // ---------- 9. Aplica a fonte Instrument Sans em tudo ----------
        if (instrumentSans != null)
        {
            TMP_Text[] todosOsTextos = canvasGO.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in todosOsTextos) t.font = instrumentSans;
        }

        // ---------- 10. Conecta tudo automaticamente no AdminManager.cs ----------
        AdminManager adminManager = canvasGO.GetComponentInChildren<AdminManager>(true);
        if (adminManager != null)
        {
            SerializedObject so = new SerializedObject(adminManager);
            AtribuirObjeto(so, "totalAlunosText", totalAlunosTxt);
            AtribuirObjeto(so, "mediaText", mediaTxt);
            AtribuirObjeto(so, "progressRingBg", anelBgImg);
            AtribuirObjeto(so, "progressRingFill", anelFillImg);
            AtribuirSprite(so, "ringSpriteVerde", "progress-ring-green");
            AtribuirSprite(so, "ringSpriteVermelho", "progress-ring-red");
            AtribuirSprite(so, "medalOuro", "rank-medal-gold");
            AtribuirSprite(so, "medalPrata", "rank-medal-silver");
            AtribuirSprite(so, "medalBronze", "rank-medal-bronze");
            AtribuirSprite(so, "badgePadrao", "rank-badge-default");
            SerializedProperty popupProp = so.FindProperty("popupConfirmacao");
            if (popupProp != null) popupProp.objectReferenceValue = popup;

            // Turmas
            AtribuirObjeto(so, "novaTurmaInput", novaTurmaInputField);
            AtribuirObjeto(so, "turmasContainer", FindDeepChild(turmasScrollT != null ? turmasScrollT : painelTurmas.transform, "Content"));
            AtribuirObjeto(so, "turmaItemPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/TurmaItem.prefab"));
            AtribuirObjeto(so, "rankingTurmaContainer", rankingTurmaContentGO);
            AtribuirObjeto(so, "rankingTurmaItemPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/RankingTurmaItem.prefab"));
            AtribuirObjeto(so, "turmaAtualText", turmaAtualTxt);
            AtribuirObjeto(so, "rankingTurmaScrollViewGO", rankingTurmaContentGO);
            AtribuirObjeto(so, "rankingTurmaHeaderGO", tabelaHeaderRankingTurma);
            AtribuirObjeto(so, "painelTurmasOuterScrollGO", outerScroll);
            AtribuirObjeto(so, "cardRT", cardRT);
            AtribuirObjeto(so, "tabActiveBgRT", tabActiveRT);

            so.ApplyModifiedProperties();

            ConectarClique(resetarTudoRow.GetComponent<Button>(), adminManager.OnResetarTudoClicked);
            ConectarClique(tabAlunos.GetComponent<Button>(), adminManager.MostrarPainelAlunos);
            ConectarClique(tabTurmas.GetComponent<Button>(), adminManager.MostrarPainelTurmas);
            ConectarClique(tabGraficos.GetComponent<Button>(), adminManager.MostrarPainelGrafico);
            ConectarClique(sair.GetComponent<Button>(), adminManager.OnSairButtonClicked);
            ConectarClique(botaoSim.GetComponent<Button>(), adminManager.OnConfirmarSairClicked);
            ConectarClique(botaoNao.GetComponent<Button>(), adminManager.OnCancelarSairClicked);
            ConectarClique(botaoCriarGO.GetComponent<Button>(), adminManager.OnCriarTurmaClicked);
        }

        EditorUtility.SetDirty(canvasGO);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGO.GetComponent<RectTransform>());
        Debug.Log("AdminScene reconstruída com sucesso! Confira o resultado na aba Game/Scene.");
    }

    // Estiliza um "GrupoMx" inteiro: percentuais em cima, duas barras tipo pílula (com
    // trilha de fundo cinza + preenchimento colorido que já é calculado pelo
    // AdminManager.cs), e o nome da questão embaixo.
    private static void EstilizarGrupoGrafico(Transform grupo, string labelQuestao)
    {
        LayoutElement grupoLE = grupo.GetComponent<LayoutElement>();
        if (grupoLE == null) grupoLE = grupo.gameObject.AddComponent<LayoutElement>();
        grupoLE.preferredWidth = 130f;

        VerticalLayoutGroup grupoLayout = grupo.GetComponent<VerticalLayoutGroup>();
        if (grupoLayout == null) grupoLayout = grupo.gameObject.AddComponent<VerticalLayoutGroup>();
        grupoLayout.spacing = 8;
        grupoLayout.childAlignment = TextAnchor.UpperCenter;
        grupoLayout.childControlWidth = true;
        grupoLayout.childControlHeight = false;
        grupoLayout.childForceExpandWidth = true;
        grupoLayout.childForceExpandHeight = false;

        // Linha dos dois percentuais (lado a lado, em cima)
        Transform pctAcertoT = grupo.Find("PercentualAcertoText");
        Transform pctErroT = grupo.Find("PercentualErroText");
        GameObject linhaPct = GetOrCreate(grupo, "LinhaPercentual", typeof(HorizontalLayoutGroup));
        linhaPct.transform.SetSiblingIndex(0);
        LayoutElement linhaPctLE = linhaPct.GetComponent<LayoutElement>();
        if (linhaPctLE == null) linhaPctLE = linhaPct.AddComponent<LayoutElement>();
        linhaPctLE.preferredHeight = 32f;
        HorizontalLayoutGroup linhaPctLayout = linhaPct.GetComponent<HorizontalLayoutGroup>();
        linhaPctLayout.childAlignment = TextAnchor.MiddleCenter;
        linhaPctLayout.spacing = 4;
        linhaPctLayout.childControlWidth = true;
        linhaPctLayout.childControlHeight = true;
        linhaPctLayout.childForceExpandWidth = true;
        linhaPctLayout.childForceExpandHeight = false;
        if (pctAcertoT != null)
        {
            pctAcertoT.SetParent(linhaPct.transform, true);
            TMP_Text pctAcertoTxt = pctAcertoT.GetComponent<TMP_Text>();
            pctAcertoTxt.color = TextDark;
            pctAcertoTxt.fontSize = 22;
            pctAcertoTxt.alignment = TextAlignmentOptions.Center;
        }
        if (pctErroT != null)
        {
            pctErroT.SetParent(linhaPct.transform, true);
            TMP_Text pctErroTxt = pctErroT.GetComponent<TMP_Text>();
            pctErroTxt.color = TextDark;
            pctErroTxt.fontSize = 22;
            pctErroTxt.alignment = TextAlignmentOptions.Center;
        }

        // PainelBarras: duas "trilhas" lado a lado, altura fixa (bate com o cálculo de
        // 55% que o AdminManager.cs já usa: alturaMaxima = painelGrafico.height * 0.55f)
        const float alturaTrilha = 720f;
        Transform painelBarrasT = grupo.Find("PainelBarras");
        GameObject painelBarras = painelBarrasT != null ? painelBarrasT.gameObject
            : GetOrCreate(grupo, "PainelBarras", typeof(RectTransform));
        painelBarras.transform.SetSiblingIndex(1);
        LayoutElement painelBarrasLE = painelBarras.GetComponent<LayoutElement>();
        if (painelBarrasLE == null) painelBarrasLE = painelBarras.AddComponent<LayoutElement>();
        painelBarrasLE.preferredHeight = alturaTrilha;
        painelBarrasLE.minHeight = alturaTrilha;
        // Força de verdade: o "grupo" pai tem childControlHeight desligado, então o
        // LayoutElement.preferredHeight sozinho não é suficiente — sem isso a altura real
        // ficava pequena/errada, empurrando tudo pro topo em vez de crescer de baixo
        RectTransform painelBarrasRT = painelBarras.GetComponent<RectTransform>();
        painelBarrasRT.sizeDelta = new Vector2(painelBarrasRT.sizeDelta.x, alturaTrilha);
        HorizontalLayoutGroup painelBarrasLayout = painelBarras.GetComponent<HorizontalLayoutGroup>();
        if (painelBarrasLayout == null) painelBarrasLayout = painelBarras.AddComponent<HorizontalLayoutGroup>();
        painelBarrasLayout.spacing = 14;
        painelBarrasLayout.childAlignment = TextAnchor.LowerCenter;
        painelBarrasLayout.childControlWidth = true;
        painelBarrasLayout.childControlHeight = true;
        painelBarrasLayout.childForceExpandWidth = false;
        painelBarrasLayout.childForceExpandHeight = true;

        // Busca profunda (não só direto no grupo) — funciona tanto na primeira execução
        // (BarraAcerto ainda dentro de PainelBarras) quanto nas seguintes (já dentro do
        // SlotAcerto/SlotErro que a gente criou)
        EstilizarSlotBarra(painelBarras.transform, FindDeepChild(grupo, "BarraAcerto"), "SlotAcerto", "bar-fill-green", ConcluidoIcon, alturaTrilha);
        EstilizarSlotBarra(painelBarras.transform, FindDeepChild(grupo, "BarraErro"), "SlotErro", "bar-fill-red", EmBreveIcon, alturaTrilha);

        // Nome da questão embaixo
        Transform labelT = grupo.Find("LabelText");
        if (labelT != null)
        {
            labelT.SetSiblingIndex(2);
            LayoutElement labelLE = labelT.GetComponent<LayoutElement>();
            if (labelLE == null) labelLE = labelT.gameObject.AddComponent<LayoutElement>();
            labelLE.preferredHeight = 32f;
            labelLE.preferredWidth = 130f;
            TMP_Text labelTxt = labelT.GetComponent<TMP_Text>();
            labelTxt.text = labelQuestao;
            labelTxt.color = TextDark;
            labelTxt.fontSize = 24;
            labelTxt.alignment = TextAlignmentOptions.Center;
        }
    }

    // Uma "pílula" de barra: trilha de fundo (imagem pronta) + a barra colorida de
    // verdade (a mesma que o AdminManager.cs já redimensiona), também com imagem pronta.
    private static void EstilizarSlotBarra(Transform painelBarras, Transform barra, string nomeSlot, string nomeSpriteFill, Color corFallback, float alturaTrilha)
    {
        if (barra == null) return;

        GameObject slot = GetOrCreate(painelBarras, nomeSlot, typeof(RectTransform));
        LayoutElement slotLE = slot.GetComponent<LayoutElement>();
        if (slotLE == null) slotLE = slot.AddComponent<LayoutElement>();
        slotLE.preferredWidth = 58f;

        GameObject trilha = GetOrCreate(slot.transform, "Trilha", typeof(Image));
        trilha.transform.SetAsFirstSibling(); // sempre atrás — senão cobre a barra colorida
        Stretch(trilha.GetComponent<RectTransform>());
        Image trilhaImg = trilha.GetComponent<Image>();
        bool temTrilhaPronta = ApplySprite(trilhaImg, "bar-track-bg");
        if (temTrilhaPronta) { trilhaImg.color = White; trilhaImg.type = Image.Type.Simple; }
        else
        {
            trilhaImg.color = TrilhaCinza; // fallback enquanto a imagem não existe
            ApplySprite(trilhaImg, "button-pill-filled");
            trilhaImg.type = Image.Type.Simple;
        }

        barra.SetParent(slot.transform, true);
        RectTransform barraRT = barra.GetComponent<RectTransform>();
        barraRT.anchorMin = new Vector2(0.5f, 0f);
        barraRT.anchorMax = new Vector2(0.5f, 0f);
        barraRT.pivot = new Vector2(0.5f, 0f);
        barraRT.anchoredPosition = Vector2.zero;
        barraRT.sizeDelta = new Vector2(58f, barraRT.sizeDelta.y); // largura fixa; altura o AdminManager.cs controla
        Image barraImg = barra.GetComponent<Image>();
        if (barraImg == null) barraImg = barra.gameObject.AddComponent<Image>();
        bool temBarraPronta = ApplySprite(barraImg, nomeSpriteFill);
        if (temBarraPronta) { barraImg.color = White; barraImg.type = Image.Type.Simple; }
        else
        {
            barraImg.color = corFallback; // fallback enquanto a imagem não existe
            ApplySprite(barraImg, "button-pill-filled");
            barraImg.type = Image.Type.Simple;
        }
    }

    private static void CriarItemLegenda(Transform pai, string nome, Color cor, string texto)
    {
        GameObject item = GetOrCreate(pai, nome, typeof(HorizontalLayoutGroup));
        HorizontalLayoutGroup itemLayout = item.GetComponent<HorizontalLayoutGroup>();
        itemLayout.spacing = 10;
        itemLayout.childAlignment = TextAnchor.MiddleLeft;
        itemLayout.childControlWidth = true;
        itemLayout.childControlHeight = true;
        itemLayout.childForceExpandWidth = false;
        itemLayout.childForceExpandHeight = false;

        GameObject bolinha = GetOrCreate(item.transform, "Bolinha", typeof(Image));
        Image bolinhaImg = bolinha.GetComponent<Image>();
        bolinhaImg.color = cor;
        ApplySprite(bolinhaImg, "rank-badge-default");
        bolinhaImg.type = Image.Type.Simple;
        LayoutElement bolinhaLE = bolinha.GetComponent<LayoutElement>();
        if (bolinhaLE == null) bolinhaLE = bolinha.AddComponent<LayoutElement>();
        bolinhaLE.preferredWidth = 20f;
        bolinhaLE.preferredHeight = 20f;

        GameObject texto2 = GetOrCreate(item.transform, "Texto", typeof(TextMeshProUGUI));
        TMP_Text txt = texto2.GetComponent<TMP_Text>();
        txt.text = texto;
        txt.color = TextGray;
        txt.fontSize = 22;
    }

    private static void CriarColunaHeader(Transform pai, string texto, float x1, float x2)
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
        txt.fontSize = 22;
        txt.alignment = TextAlignmentOptions.MidlineLeft;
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
        iconeLE.preferredWidth = 42f;
        iconeLE.preferredHeight = 42f;

        GameObject texto2 = GetOrCreate(conteudo.transform, "Texto", typeof(TextMeshProUGUI));
        TMP_Text txt = texto2.GetComponent<TMP_Text>();
        txt.text = texto;
        txt.color = White;
        txt.fontStyle = FontStyles.Bold;
        txt.fontSize = 28;
    }

    private static void AtribuirObjeto(SerializedObject so, string nomeCampo, Object valor)
    {
        SerializedProperty prop = so.FindProperty(nomeCampo);
        if (prop != null) prop.objectReferenceValue = valor;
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
        float maxY = 1f - yimgTop / cardH;
        float minY = 1f - yimgBottom / cardH;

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