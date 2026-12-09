using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Firebase.Firestore;
using System.Threading.Tasks;

public class MissionsManager : MonoBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private GameObject mission1CompletedBadge;

    [Header("Popup de Confirmação")]
    [SerializeField] private GameObject popupConfirmacao;

    [Header("Busca")]
    [SerializeField] private TMP_InputField searchInputField;
    [SerializeField] private Transform missionsContent;

    [Header("Carregamento")]
    [SerializeField] private GameObject loadingSpinner;

    // Nomes dos cards de missão que existem hoje na lista (os "Em breve" também
    // participam da busca, só a Missão 1 tem conteúdo de verdade por enquanto)
    private static readonly string[] NomesDosCards =
        { "Mission1Button", "Mission2Card", "Mission3Card", "Mission4Card" };

    private async void Start()
    {
        // Plano B: se por algum motivo a conexão automática (feita pelo MissionSceneBuilder)
        // não pegou, tenta achar os objetos sozinho pelo nome, em vez de simplesmente falhar.
        if (searchInputField == null)
        {
            GameObject searchBarGO = GameObject.Find("SearchBar");
            if (searchBarGO != null) searchInputField = searchBarGO.GetComponent<TMP_InputField>();
        }
        if (missionsContent == null)
        {
            GameObject contentGO = GameObject.Find("Content");
            if (contentGO != null) missionsContent = contentGO.transform;
        }
        if (loadingSpinner == null)
        {
            loadingSpinner = GameObject.Find("LoadingSpinner");
        }

        if (loadingSpinner != null) loadingSpinner.SetActive(true);

        while (!FirebaseManager.IsReady)
            await Task.Delay(100);

        string currentPlayer = PlayerPrefs.GetString("CurrentPlayer", "");
        if (playerNameText != null)
            playerNameText.text = "<size=60%>Olá,</size>\n<b>" + currentPlayer + "!</b>";

        if (popupConfirmacao != null)
            popupConfirmacao.SetActive(false);

        await CheckMission1Status(currentPlayer);

        if (loadingSpinner != null) loadingSpinner.SetActive(false);

        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(OnBuscaAlterada); // evita ficar duplicado
            searchInputField.onValueChanged.AddListener(OnBuscaAlterada);
        }
        else
        {
            Debug.LogWarning("MissionsManager: não achei o campo de busca (searchInputField). " +
                "A busca não vai funcionar até isso ser conectado.");
        }

        if (missionsContent == null)
        {
            Debug.LogWarning("MissionsManager: não achei a lista de missões (missionsContent). " +
                "A busca não vai funcionar até isso ser conectado.");
        }
    }

    private async Task CheckMission1Status(string playerName)
    {
        try
        {
            DocumentSnapshot snapshot = await FirebaseManager.Db
                .Collection("players")
                .Document(playerName)
                .GetSnapshotAsync();

            if (snapshot.Exists && snapshot.ContainsField("mission1Score"))
            {
                int score = snapshot.GetValue<int>("mission1Score");
                if (score >= 0 && mission1CompletedBadge != null)
                    mission1CompletedBadge.SetActive(true);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao checar missão: " + e.Message);
        }
    }

    // Chamado toda vez que o usuário digita/apaga algo na barra de busca.
    // Esconde os cards cujo nome não bate com o texto digitado; mostra todos de novo
    // quando o campo fica vazio.
    public void OnBuscaAlterada(string textoDigitado)
    {
        Debug.Log("Busca alterada: '" + textoDigitado + "'"); // temporário, pra debug — pode remover depois

        if (missionsContent == null) return;

        string busca = textoDigitado.Trim().ToLowerInvariant();

        foreach (string nomeCard in NomesDosCards)
        {
            Transform card = missionsContent.Find(nomeCard);
            if (card == null) continue;

            if (string.IsNullOrEmpty(busca))
            {
                card.gameObject.SetActive(true);
                continue;
            }

            TMP_Text nomeMissaoTxt = BuscarTextoNomeMissao(card);
            bool corresponde = nomeMissaoTxt != null
                && nomeMissaoTxt.text.ToLowerInvariant().Contains(busca);
            card.gameObject.SetActive(corresponde);
        }
    }

    private TMP_Text BuscarTextoNomeMissao(Transform card)
    {
        Transform textColumn = card.Find("TextColumn");
        if (textColumn == null) return null;
        Transform nomeMissaoT = textColumn.Find("NomeMissao");
        return nomeMissaoT != null ? nomeMissaoT.GetComponent<TMP_Text>() : null;
    }

    public void OnMission1ButtonClicked() { SceneManager.LoadScene("BriefingScene"); }
    public void OnRankingButtonClicked() { SceneManager.LoadScene("RankingScene"); }
    public void OnSairButtonClicked() { if (popupConfirmacao != null) popupConfirmacao.SetActive(true); }
    public void OnConfirmarSairClicked() { PlayerPrefs.DeleteKey("CurrentPlayer"); SceneManager.LoadScene("LoginScene"); }
    public void OnCancelarSairClicked() { if (popupConfirmacao != null) popupConfirmacao.SetActive(false); }
}