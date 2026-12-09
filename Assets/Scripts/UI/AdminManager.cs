using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;
using Firebase.Firestore;
using System.Threading.Tasks;
using UnityEngine.UI;

public class AdminManager : MonoBehaviour
{
    [Header("Resumo")]
    [SerializeField] private TMP_Text totalAlunosText;
    [SerializeField] private TMP_Text mediaText;
    [SerializeField] private Image progressRingBg;
    [SerializeField] private Image progressRingFill;
    [SerializeField] private Sprite ringSpriteVerde;
    [SerializeField] private Sprite ringSpriteVermelho;
    [SerializeField] private float notaCorteVerde = 3f; // média >= isso => verde, senão vermelho

    [Header("Painéis")]
    [SerializeField] private GameObject painelAlunos;
    [SerializeField] private GameObject painelGrafico;
    [SerializeField] private GameObject painelTurmas;
    [SerializeField] private GameObject painelTurmasOuterScrollGO; // o ScrollView "de fora" que envolve o PainelTurmas

    [Header("Popup de Confirmação (Sair)")]
    [SerializeField] private GameObject popupConfirmacao;

    [Header("Lista de Alunos")]
    [SerializeField] private Transform alunosContainer;
    [SerializeField] private GameObject alunoItemPrefab;

    [Header("Badges de posição (mesmo esquema do Ranking)")]
    [SerializeField] private Sprite medalOuro;
    [SerializeField] private Sprite medalPrata;
    [SerializeField] private Sprite medalBronze;
    [SerializeField] private Sprite badgePadrao;

    [Header("Gráfico")]
    [SerializeField] private float alturaMaximaBarras = 720f; // bate com a altura da trilha no visual
    [SerializeField] private RectTransform[] barrasAcerto;
    [SerializeField] private RectTransform[] barrasErro;
    [SerializeField] private TMP_Text[] labelsPercentualAcerto;
    [SerializeField] private TMP_Text[] labelsPercentualErro;
    [SerializeField] private TMP_Text totalCadastradosText;
    [SerializeField] private TMP_Text totalCompletaramText;

    [Header("Turmas")]
    [SerializeField] private TMP_InputField novaTurmaInput;
    [SerializeField] private Transform turmasContainer;
    [SerializeField] private GameObject turmaItemPrefab;
    [SerializeField] private Transform rankingTurmaContainer;
    [SerializeField] private GameObject rankingTurmaItemPrefab;
    [SerializeField] private TMP_Text turmaAtualText;
    [SerializeField] private GameObject rankingTurmaScrollViewGO; // pra ativar/desativar o ScrollView inteiro
    [SerializeField] private GameObject rankingTurmaHeaderGO; // cabeçalho de colunas (#, Usuário, Pontuação, Combo, Resetar)

    [Header("Card dinâmico (cresce quando o ranking da turma abre)")]
    [SerializeField] private RectTransform cardRT;
    [SerializeField] private float cardOffsetMinYNormal = 0f;
    [SerializeField] private float cardOffsetMinYExpandido = -400f;

    [Header("Destaque da Nav Bar (acompanha a aba clicada)")]
    [SerializeField] private RectTransform tabActiveBgRT;
    [SerializeField] private float tabPosXAlunos = 18.5f;
    [SerializeField] private float tabPosXTurmas = 206.5f;
    [SerializeField] private float tabPosXGraficos = 406.5f;

    private List<PlayerData> todosJogadores = new List<PlayerData>();
    private List<string> todasTurmas = new List<string>();
    private string turmaSelecionada = "";

    private async void Start()
    {
        if (popupConfirmacao != null) popupConfirmacao.SetActive(false);
        FecharRankingTurma(); // ranking da turma nasce fechado

        while (!FirebaseManager.IsReady)
            await Task.Delay(100);

        // Se a cena foi trocada enquanto esperava o Firebase, este objeto já não existe mais —
        // para aqui, em vez de tentar mexer em coisa destruída (era isso que causava o erro
        // "MissingReferenceException" ao sair rápido da tela)
        if (this == null) return;

        await CarregarDados();

        if (this == null) return;

        MostrarResumo();
        MostrarPainelAlunos();
    }

    private async Task CarregarDados()
    {
        todosJogadores.Clear();
        todasTurmas.Clear();

        try
        {
            QuerySnapshot playersSnapshot = await FirebaseManager.Db
                .Collection("players")
                .GetSnapshotAsync();

            foreach (DocumentSnapshot doc in playersSnapshot.Documents)
            {
                PlayerData p = new PlayerData
                {
                    playerName = doc.ContainsField("playerName") ? doc.GetValue<string>("playerName") : doc.Id,
                    turma = doc.ContainsField("turma") ? doc.GetValue<string>("turma") : "",
                    mission1Score = doc.ContainsField("mission1Score") ? doc.GetValue<int>("mission1Score") : -1,
                    maxCombo = doc.ContainsField("maxCombo") ? doc.GetValue<int>("maxCombo") : 0,
                    mission1Answers = doc.ContainsField("mission1Answers") ? new List<bool>(doc.GetValue<List<bool>>("mission1Answers")) : new List<bool>(),
                    mission1ChosenAnswers = doc.ContainsField("mission1ChosenAnswers") ? new List<int>(doc.GetValue<List<int>>("mission1ChosenAnswers")) : new List<int>()
                };
                todosJogadores.Add(p);
            }

            QuerySnapshot turmasSnapshot = await FirebaseManager.Db
                .Collection("turmas")
                .GetSnapshotAsync();

            foreach (DocumentSnapshot doc in turmasSnapshot.Documents)
                todasTurmas.Add(doc.Id);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao carregar dados: " + e.Message);
        }
    }

    // Total de alunos + média com o anel de progresso (verde/vermelho dinâmico,
    // preenchimento proporcional à nota real de 0 a 5)
    private void MostrarResumo()
    {
        List<PlayerData> jogadores = todosJogadores.FindAll(p => p.mission1Score >= 0);
        int total = jogadores.Count;
        float media = 0;

        if (total > 0)
        {
            int soma = 0;
            foreach (PlayerData p in jogadores) soma += p.mission1Score;
            media = (float)soma / total;
        }

        if (totalAlunosText != null) totalAlunosText.text = total.ToString();
        if (mediaText != null) mediaText.text = media.ToString("F1").Replace(".", ",") + " de 5";

        float fracao = Mathf.Clamp01(media / 5f);
        bool boa = media >= notaCorteVerde;

        if (progressRingFill != null)
        {
            progressRingFill.sprite = boa ? ringSpriteVerde : ringSpriteVermelho;
            progressRingFill.type = Image.Type.Filled;
            progressRingFill.fillMethod = Image.FillMethod.Radial360;
            progressRingFill.fillOrigin = (int)Image.Origin360.Top;
            progressRingFill.fillClockwise = true;
            progressRingFill.fillAmount = fracao;
        }
    }

    public void MostrarPainelAlunos()
    {
        painelAlunos.SetActive(true);
        painelGrafico.SetActive(false);
        painelTurmas.SetActive(false);
        if (painelTurmasOuterScrollGO != null) painelTurmasOuterScrollGO.SetActive(false);
        AtualizarAbaAtiva(tabPosXAlunos);

        foreach (Transform filho in alunosContainer)
            Destroy(filho.gameObject);

        List<PlayerData> jogadores = todosJogadores.FindAll(p => p.mission1Score >= 0);
        jogadores.Sort((a, b) => b.mission1Score.CompareTo(a.mission1Score));

        // LOG TEMPORÁRIO — só pra descobrir o número real. Pode apagar depois.
        Debug.Log("[DEBUG] Total no todosJogadores: " + todosJogadores.Count + " | Com missão concluída: " + jogadores.Count);

        for (int i = 0; i < jogadores.Count; i++)
        {
            PlayerData jogador = jogadores[i];
            int posicao = i + 1;
            GameObject item = Instantiate(alunoItemPrefab, alunosContainer);

            item.transform.Find("PosicaoText").GetComponent<TMP_Text>().text = posicao.ToString();
            item.transform.Find("NomeText").GetComponent<TMP_Text>().text = jogador.playerName;
            item.transform.Find("PontuacaoText").GetComponent<TMP_Text>().text = jogador.mission1Score + " de 5";
            item.transform.Find("ComboText").GetComponent<TMP_Text>().text = "<sprite name=\"fire\"> " + jogador.maxCombo;

            // Fundo agora é IRMÃO de PosicaoText, não filho — o path mudou
            Transform fundoT = item.transform.Find("Fundo");
            if (fundoT != null)
            {
                Image fundoImg = fundoT.GetComponent<Image>();
                Sprite spriteEscolhido = posicao == 1 ? medalOuro
                    : posicao == 2 ? medalPrata
                    : posicao == 3 ? medalBronze
                    : badgePadrao;
                if (spriteEscolhido != null) fundoImg.sprite = spriteEscolhido;
            }

            string nome = jogador.playerName;
            item.transform.Find("BotaoReset").GetComponent<Button>().onClick.AddListener(() =>
            {
                ResetarAluno(nome);
            });
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(alunosContainer.GetComponent<RectTransform>());
    }

    public void MostrarPainelGrafico()
    {
        painelAlunos.SetActive(false);
        painelGrafico.SetActive(true);
        painelTurmas.SetActive(false);
        if (painelTurmasOuterScrollGO != null) painelTurmasOuterScrollGO.SetActive(false);
        AtualizarAbaAtiva(tabPosXGraficos);

        List<PlayerData> jogadores = todosJogadores.FindAll(p => p.mission1Score >= 0);
        int totalCompletaram = jogadores.Count;
        int totalCadastrados = todosJogadores.Count;

        if (totalCadastradosText != null)
            totalCadastradosText.text = "Total cadastrados: " + totalCadastrados;

        if (totalCompletaramText != null)
            totalCompletaramText.text = "Completaram a missão: " + totalCompletaram;

        if (totalCompletaram == 0) return;

        int[] acertos = new int[5];

        foreach (PlayerData jogador in jogadores)
        {
            if (jogador.mission1Answers == null) continue;
            for (int i = 0; i < jogador.mission1Answers.Count && i < 5; i++)
            {
                if (jogador.mission1Answers[i])
                    acertos[i]++;
            }
        }

        // Altura fixa (bate com o tamanho real da trilha configurado no visual — não
        // depende de calcular em cima do tamanho do painel, que pode não estar
        // atualizado ainda bem na hora que a tela acabou de ser ativada)
        float alturaMaxima = alturaMaximaBarras;

        for (int i = 0; i < 5; i++)
        {
            float percentAcerto = (float)acertos[i] / totalCompletaram;
            float percentErro = 1f - percentAcerto;

            if (barrasAcerto != null && i < barrasAcerto.Length)
                barrasAcerto[i].sizeDelta = new Vector2(barrasAcerto[i].sizeDelta.x, alturaMaxima * percentAcerto);

            if (barrasErro != null && i < barrasErro.Length)
                barrasErro[i].sizeDelta = new Vector2(barrasErro[i].sizeDelta.x, alturaMaxima * percentErro);

            if (labelsPercentualAcerto != null && i < labelsPercentualAcerto.Length)
                labelsPercentualAcerto[i].text = Mathf.RoundToInt(percentAcerto * 100) + "%";

            if (labelsPercentualErro != null && i < labelsPercentualErro.Length)
                labelsPercentualErro[i].text = Mathf.RoundToInt(percentErro * 100) + "%";
        }
    }

    public void MostrarPainelTurmas()
    {
        painelAlunos.SetActive(false);
        painelGrafico.SetActive(false);
        painelTurmas.SetActive(true);
        if (painelTurmasOuterScrollGO != null) painelTurmasOuterScrollGO.SetActive(true);
        AtualizarAbaAtiva(tabPosXTurmas);

        // Toda vez que entra na aba Turmas do zero, o ranking fica escondido e o
        // card volta pro tamanho normal — só abre de novo se clicar em "Ver ranking"
        FecharRankingTurma();

        AtualizarListaTurmas();
    }

    private void AtualizarAbaAtiva(float posX)
    {
        if (tabActiveBgRT != null)
            tabActiveBgRT.anchoredPosition = new Vector2(posX, tabActiveBgRT.anchoredPosition.y);
    }

    private void FecharRankingTurma()
    {
        turmaSelecionada = "";
        if (turmaAtualText != null) turmaAtualText.gameObject.SetActive(false);
        if (rankingTurmaScrollViewGO != null) rankingTurmaScrollViewGO.SetActive(false);
        if (rankingTurmaHeaderGO != null) rankingTurmaHeaderGO.SetActive(false);
        // if (cardRT != null) cardRT.offsetMin = new Vector2(cardRT.offsetMin.x, cardOffsetMinYNormal);
        // ↑ desativado: o ScrollView "de fora" (PainelTurmasOuterScroll) resolve o espaço
        // sozinho agora, não precisa mais redimensionar o card manualmente
    }

    private void AtualizarListaTurmas()
    {
        foreach (Transform filho in turmasContainer)
            Destroy(filho.gameObject);

        foreach (string turma in todasTurmas)
        {
            GameObject item = Instantiate(turmaItemPrefab, turmasContainer);
            item.transform.Find("NomeTurmaText").GetComponent<TMP_Text>().text = turma;

            string nomeTurma = turma;
            item.transform.Find("BotaoVerRanking").GetComponent<Button>().onClick.AddListener(() =>
            {
                MostrarRankingTurma(nomeTurma);
            });

            item.transform.Find("BotaoDeletarTurma").GetComponent<Button>().onClick.AddListener(() =>
            {
                DeletarTurma(nomeTurma);
            });
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(turmasContainer.GetComponent<RectTransform>());
    }

    public async void OnCriarTurmaClicked()
    {
        string nomeTurma = novaTurmaInput.text.Trim();
        if (string.IsNullOrEmpty(nomeTurma)) return;

        if (todasTurmas.Contains(nomeTurma))
        {
            Debug.Log("Turma já existe!");
            return;
        }

        try
        {
            await FirebaseManager.Db
                .Collection("turmas")
                .Document(nomeTurma)
                .SetAsync(new Dictionary<string, object> { { "nome", nomeTurma } });

            todasTurmas.Add(nomeTurma);
            novaTurmaInput.text = "";
            AtualizarListaTurmas();
            Debug.Log("Turma criada no Firestore: " + nomeTurma);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao criar turma: " + e.Message);
        }
    }

    private async void DeletarTurma(string nomeTurma)
    {
        try
        {
            await FirebaseManager.Db
                .Collection("turmas")
                .Document(nomeTurma)
                .DeleteAsync();

            todasTurmas.Remove(nomeTurma);
            AtualizarListaTurmas();

            if (turmaSelecionada == nomeTurma)
            {
                turmaSelecionada = "";
                if (turmaAtualText != null) turmaAtualText.text = "";
                foreach (Transform filho in rankingTurmaContainer)
                    Destroy(filho.gameObject);
            }
            Debug.Log("Turma deletada: " + nomeTurma);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao deletar turma: " + e.Message);
        }
    }

    private void MostrarRankingTurma(string nomeTurma)
    {
        turmaSelecionada = nomeTurma;

        // Abre o ranking: mostra título + ScrollView, e expande o card
        if (turmaAtualText != null)
        {
            turmaAtualText.gameObject.SetActive(true);
            turmaAtualText.text = "Ranking da " + nomeTurma;
        }
        if (rankingTurmaScrollViewGO != null) rankingTurmaScrollViewGO.SetActive(true);
        if (rankingTurmaContainer != null) rankingTurmaContainer.gameObject.SetActive(true); // segurança extra
        if (rankingTurmaHeaderGO != null) rankingTurmaHeaderGO.SetActive(true);
        // if (cardRT != null) cardRT.offsetMin = new Vector2(cardRT.offsetMin.x, cardOffsetMinYExpandido);
        // ↑ desativado, mesmo motivo do de cima

        foreach (Transform filho in rankingTurmaContainer)
            Destroy(filho.gameObject);

        List<PlayerData> jogadores = todosJogadores.FindAll(p => p.turma == nomeTurma && p.mission1Score >= 0);
        jogadores.Sort((a, b) =>
        {
            if (b.mission1Score != a.mission1Score)
                return b.mission1Score.CompareTo(a.mission1Score);
            return b.maxCombo.CompareTo(a.maxCombo);
        });

        for (int i = 0; i < jogadores.Count; i++)
        {
            PlayerData jogador = jogadores[i];
            int posicaoNum = i + 1;
            GameObject item = Instantiate(rankingTurmaItemPrefab, rankingTurmaContainer);

            item.transform.Find("PosicaoText").GetComponent<TMP_Text>().text = posicaoNum.ToString();
            item.transform.Find("NomeText").GetComponent<TMP_Text>().text = jogador.playerName;
            item.transform.Find("PontuacaoText").GetComponent<TMP_Text>().text = jogador.mission1Score + " de 5";
            item.transform.Find("ComboText").GetComponent<TMP_Text>().text = "<sprite name=\"fire\"> " + jogador.maxCombo;

            // Fundo agora é IRMÃO de PosicaoText, não filho — o path mudou
            Transform fundoT = item.transform.Find("Fundo");
            if (fundoT != null)
            {
                Image fundoImg = fundoT.GetComponent<Image>();
                Sprite spriteEscolhido = posicaoNum == 1 ? medalOuro
                    : posicaoNum == 2 ? medalPrata
                    : posicaoNum == 3 ? medalBronze
                    : badgePadrao;
                if (spriteEscolhido != null) fundoImg.sprite = spriteEscolhido;
            }

            string nome = jogador.playerName;
            Transform resetT = item.transform.Find("BotaoReset");
            if (resetT != null)
            {
                resetT.GetComponent<Button>().onClick.AddListener(() =>
                {
                    ResetarAluno(nome);
                    MostrarRankingTurma(nomeTurma); // atualiza a lista depois de resetar
                });
            }
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rankingTurmaContainer.GetComponent<RectTransform>());

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rankingTurmaContainer.GetComponent<RectTransform>());
    }

    private async void ResetarAluno(string playerName)
    {
        try
        {
            await FirebaseManager.Db
                .Collection("players")
                .Document(playerName)
                .UpdateAsync(new Dictionary<string, object>
                {
                    { "mission1Score", -1 },
                    { "maxCombo", 0 },
                    { "mission1Answers", new List<bool>() },
                    { "mission1ChosenAnswers", new List<int>() }
                });

            PlayerData player = todosJogadores.Find(p => p.playerName == playerName);
            if (player != null)
            {
                player.mission1Score = -1;
                player.maxCombo = 0;
                player.mission1Answers = new List<bool>();
                player.mission1ChosenAnswers = new List<int>();
            }

            MostrarResumo();
            MostrarPainelAlunos();
            Debug.Log("Aluno resetado: " + playerName);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao resetar aluno: " + e.Message);
        }
    }

    // Reseta TODOS os alunos de uma vez (novo — não existia antes)
    public async void OnResetarTudoClicked()
    {
        List<PlayerData> jogadores = todosJogadores.FindAll(p => p.mission1Score >= 0);
        if (jogadores.Count == 0) return;

        try
        {
            foreach (PlayerData jogador in jogadores)
            {
                await FirebaseManager.Db
                    .Collection("players")
                    .Document(jogador.playerName)
                    .UpdateAsync(new Dictionary<string, object>
                    {
                        { "mission1Score", -1 },
                        { "maxCombo", 0 },
                        { "mission1Answers", new List<bool>() },
                        { "mission1ChosenAnswers", new List<int>() }
                    });

                jogador.mission1Score = -1;
                jogador.maxCombo = 0;
                jogador.mission1Answers = new List<bool>();
                jogador.mission1ChosenAnswers = new List<int>();
            }

            MostrarResumo();
            MostrarPainelAlunos();
            Debug.Log("Todos os alunos foram resetados!");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao resetar todos: " + e.Message);
        }
    }

    public void OnSairButtonClicked()
    {
        if (popupConfirmacao != null) popupConfirmacao.SetActive(true);
    }

    public void OnConfirmarSairClicked()
    {
        SceneManager.LoadScene("LoginScene");
    }

    public void OnCancelarSairClicked()
    {
        if (popupConfirmacao != null) popupConfirmacao.SetActive(false);
    }

    public void OnVoltarButtonClicked()
    {
        SceneManager.LoadScene("LoginScene");
    }
}