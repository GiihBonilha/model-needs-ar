using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;
using Firebase.Firestore;
using System.Threading.Tasks;
using UnityEngine.UI;

public class RankingManager : MonoBehaviour
{
    [SerializeField] private Transform rankingContainer;
    [SerializeField] private GameObject rankingItemPrefab;
    [SerializeField] private TMP_Text playerNameText;

    [Header("Popup de Confirmação (Sair)")]
    [SerializeField] private GameObject popupConfirmacao;

    [Header("Badges de posição (arraste os sprites aqui)")]
    [SerializeField] private Sprite medalOuro;
    [SerializeField] private Sprite medalPrata;
    [SerializeField] private Sprite medalBronze;
    [SerializeField] private Sprite badgePadrao;

    private async void Start()
    {
        if (popupConfirmacao != null) popupConfirmacao.SetActive(false);

        // Isso precisa acontecer AQUI (em tempo de execução), não no Editor Script —
        // senão o nome fica gravado fixo na cena, sem atualizar quando alguém loga de verdade
        if (playerNameText != null)
        {
            string currentPlayer = PlayerPrefs.GetString("CurrentPlayer", "");
            playerNameText.text = "<size=60%>Olá,</size>\n<b>" + currentPlayer + "!</b>";
        }

        while (!FirebaseManager.IsReady)
            await Task.Delay(100);

        await LoadRanking();
    }

    private async Task LoadRanking()
    {
        try
        {
            QuerySnapshot snapshot = await FirebaseManager.Db
                .Collection("players")
                .GetSnapshotAsync();

            List<PlayerData> jogadores = new List<PlayerData>();

            foreach (DocumentSnapshot doc in snapshot.Documents)
            {
                int score = doc.ContainsField("mission1Score") ? doc.GetValue<int>("mission1Score") : -1;
                if (score < 0) continue;

                PlayerData p = new PlayerData
                {
                    playerName = doc.ContainsField("playerName") ? doc.GetValue<string>("playerName") : doc.Id,
                    turma = doc.ContainsField("turma") ? doc.GetValue<string>("turma") : "",
                    mission1Score = score,
                    maxCombo = doc.ContainsField("maxCombo") ? doc.GetValue<int>("maxCombo") : 0
                };
                jogadores.Add(p);
            }

            jogadores.Sort((a, b) =>
            {
                if (b.mission1Score != a.mission1Score)
                    return b.mission1Score.CompareTo(a.mission1Score);
                return b.maxCombo.CompareTo(a.maxCombo);
            });

            for (int i = 0; i < jogadores.Count; i++)
            {
                PlayerData jogador = jogadores[i];
                int posicao = i + 1;
                GameObject item = Instantiate(rankingItemPrefab, rankingContainer);

                item.transform.Find("PosicaoText").GetComponent<TMP_Text>().text = posicao.ToString();
                item.transform.Find("NomeText").GetComponent<TMP_Text>().text = jogador.playerName;
                item.transform.Find("PontuacaoText").GetComponent<TMP_Text>().text = jogador.mission1Score + " de 5";
                item.transform.Find("ComboText").GetComponent<TMP_Text>().text = "<sprite name=\"fire\"> " + jogador.maxCombo;

                // Fundo do círculo de posição: medalha nos 3 primeiros, azul padrão nos demais
                // (Fundo agora é IRMÃO de PosicaoText, não filho — o path mudou)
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
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rankingContainer.GetComponent<RectTransform>());
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao carregar ranking: " + e.Message);
        }
    }

    public void OnVoltarButtonClicked() { SceneManager.LoadScene("MissionScene"); }

    // Agora só abre o popup — o logout de verdade só acontece se confirmar
    public void OnSairButtonClicked()
    {
        if (popupConfirmacao != null) popupConfirmacao.SetActive(true);
    }

    public void OnConfirmarSairClicked()
    {
        PlayerPrefs.DeleteKey("CurrentPlayer");
        SceneManager.LoadScene("LoginScene");
    }

    public void OnCancelarSairClicked()
    {
        if (popupConfirmacao != null) popupConfirmacao.SetActive(false);
    }
}