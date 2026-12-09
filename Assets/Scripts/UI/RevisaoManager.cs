using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using Firebase.Firestore;
using System.Threading.Tasks;

public class RevisaoManager : MonoBehaviour
{
    [SerializeField] private Transform revisaoContainer;
    [SerializeField] private GameObject revisaoItemPrefab;
    [SerializeField] private GameObject opcaoItemPrefab; // arraste o OpcaoItem.prefab (Assets/Resources)

    [Header("Fundos das opções (arraste os sprites)")]
    [SerializeField] private Sprite fundoBranco;
    [SerializeField] private Sprite fundoVerde;
    [SerializeField] private Sprite fundoVermelho;

    private static readonly Color VerdeFundo = new Color32(0xD6, 0xF4, 0xDE, 0xFF);
    private static readonly Color VerdeBorda = new Color32(0x34, 0xC7, 0x59, 0xFF);
    private static readonly Color VermelhoFundo = new Color32(0xFC, 0xDD, 0xDD, 0xFF);
    private static readonly Color VermelhoBorda = new Color32(0xEF, 0x44, 0x44, 0xFF);
    private static readonly Color CinzaFundo = new Color32(0xF3, 0xF5, 0xF7, 0xFF);
    private static readonly Color CinzaBorda = new Color32(0xB0, 0xB6, 0xC0, 0xFF);
    private static readonly Color TextDark = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color White = Color.white;

    private string[] perguntas = {
        "O treinamento do modelo será:",
        "Qual abordagem de aprendizado é mais adequada?",
        "Como o sistema deve utilizar o feedback do usuário?",
        "Como essa adaptação deve acontecer?",
        "Qual deve ser o impacto das novas entradas no sistema?"
    };

    // Índice (dentro de todasRespostas[i]) da opção correta de cada pergunta
    private int[] indiceCorreto = { 1, 0, 1, 1, 2 };

    private string[][] todasRespostas = {
        new string[] { "A) Estático — treinado apenas uma vez", "B) Dinâmico — atualizado continuamente" },
        new string[] { "A) Aprendizado supervisionado", "B) Aprendizado não supervisionado", "C) Aprendizado por reforço" },
        new string[] { "A) Ignorar feedback do usuário", "B) Usar feedback para ajustar futuras recomendações", "C) Apenas registrar feedback sem alterar o modelo" },
        new string[] { "A) O sistema continua sugerindo os mesmos pratos", "B) O sistema reduz sugestões com ingredientes rejeitados", "C) O sistema reinicia as preferências do usuário" },
        new string[] { "A) Nenhum impacto nas recomendações", "B) Impacto apenas após a próxima atualização", "C) Atualização imediata das recomendações" }
    };

    private async void Start()
    {
        while (!FirebaseManager.IsReady)
            await Task.Delay(100);

        await CarregarRevisao();
    }

    private async Task CarregarRevisao()
    {
        string currentPlayer = PlayerPrefs.GetString("CurrentPlayer", "");
        if (string.IsNullOrEmpty(currentPlayer)) return;

        try
        {
            DocumentSnapshot snapshot = await FirebaseManager.Db
                .Collection("players")
                .Document(currentPlayer)
                .GetSnapshotAsync();

            if (!snapshot.Exists) return;

            List<int> mission1ChosenAnswers = snapshot.ContainsField("mission1ChosenAnswers")
                ? new List<int>(snapshot.GetValue<List<int>>("mission1ChosenAnswers"))
                : new List<int>();

            if (mission1ChosenAnswers.Count == 0) return;

            for (int i = 0; i < perguntas.Length; i++)
            {
                int escolhida = i < mission1ChosenAnswers.Count ? mission1ChosenAnswers[i] : -1;
                int correta = indiceCorreto[i];

                GameObject item = Instantiate(revisaoItemPrefab, revisaoContainer);

                Transform labelT = item.transform.Find("PerguntaLabel");
                if (labelT != null) labelT.GetComponent<TMP_Text>().text = "Pergunta " + (i + 1) + " de " + perguntas.Length;

                Transform perguntaT = item.transform.Find("PerguntaText");
                if (perguntaT != null) perguntaT.GetComponent<TMP_Text>().text = perguntas[i];

                Transform opcoesContainer = item.transform.Find("OpcoesContainer");
                if (opcoesContainer != null && opcaoItemPrefab != null)
                {
                    for (int o = 0; o < todasRespostas[i].Length; o++)
                    {
                        GameObject opcaoGO = Instantiate(opcaoItemPrefab, opcoesContainer);
                        MontarOpcao(opcaoGO, todasRespostas[i][o], o == correta, o == escolhida);
                    }
                }
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(revisaoContainer.GetComponent<RectTransform>());
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao carregar revisão: " + e.Message);
        }
    }

    // Monta visualmente uma opção: verde (certa), vermelho (errada e foi a escolhida),
    // ou cinza neutro (nem certa nem escolhida)
    private void MontarOpcao(GameObject opcaoGO, string texto, bool ehCorreta, bool foiEscolhida)
    {
        Image fundoImg = opcaoGO.GetComponent<Image>();
        TMP_Text textoTxt = opcaoGO.transform.Find("OpcaoText")?.GetComponent<TMP_Text>();
        Image radioImg = opcaoGO.transform.Find("Radio")?.GetComponent<Image>();
        GameObject checkGO = opcaoGO.transform.Find("CheckIcone")?.gameObject;

        if (textoTxt != null) textoTxt.text = texto;

        if (ehCorreta)
        {
            if (fundoImg != null) { if (fundoVerde != null) fundoImg.sprite = fundoVerde; fundoImg.color = White; }
            if (radioImg != null) radioImg.color = VerdeBorda;
            if (checkGO != null)
            {
                checkGO.SetActive(true);
                Image checkImg = checkGO.GetComponent<Image>();
                if (checkImg != null) checkImg.color = VerdeBorda;
            }
        }
        else if (foiEscolhida)
        {
            if (fundoImg != null) { if (fundoVermelho != null) fundoImg.sprite = fundoVermelho; fundoImg.color = White; }
            if (radioImg != null) radioImg.color = VermelhoBorda;
            if (checkGO != null) checkGO.SetActive(false);
        }
        else
        {
            if (fundoImg != null) { if (fundoBranco != null) fundoImg.sprite = fundoBranco; fundoImg.color = White; }
            if (radioImg != null) radioImg.color = CinzaBorda;
            if (checkGO != null) checkGO.SetActive(false);
        }

        if (textoTxt != null) textoTxt.color = TextDark;
    }

    public void OnVoltarButtonClicked() { SceneManager.LoadScene("ResultScene"); }
}