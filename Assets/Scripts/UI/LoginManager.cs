using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using Firebase.Firestore;
using System.Threading.Tasks;

[System.Serializable]
public class PlayerData
{
    public string playerName;
    public string turma;
    public int mission1Score = -1;
    public int maxCombo = 0;
    public List<bool> mission1Answers = new List<bool>();
    public List<int> mission1ChosenAnswers = new List<int>();
}

[System.Serializable]
public class PlayerDatabase
{
    public List<PlayerData> players = new List<PlayerData>();
    public List<string> turmas = new List<string>();
}

public class LoginManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField emailInputField;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Dropdown turmaDropdown;
    [SerializeField] private Button loginButton; // arraste o próprio LoginButton aqui no Inspector

    // Cor usada nos dois estados do botão Entrar — só muda a opacidade (Alpha) 
    private static readonly Color LoginButtonColor = new Color32(0x38, 0x8A, 0xF8, 0xFF); // #388AF8
    private const float AlphaInativo = 0.3f;  // ~30% opacidade, campos ainda não preenchidos
    private const float AlphaAtivo = 1f;      // 100% opacidade, pronto pra logar

    private List<string> turmas = new List<string>();

    private async void Start()
    {
        // Liga os "ouvintes" que atualizam o botão Entrar sempre que o usuário digita
        // ou escolhe uma turma
        if (emailInputField != null)
            emailInputField.onValueChanged.AddListener(_ => AtualizarEstadoBotaoEntrar());

        if (turmaDropdown != null)
            turmaDropdown.onValueChanged.AddListener(_ => AtualizarEstadoBotaoEntrar());

        AtualizarEstadoBotaoEntrar(); // estado inicial (claro/inativo)

        await WaitForFirebase();
        await CarregarTurmasDoFirestore();

        AtualizarEstadoBotaoEntrar(); // reavalia depois que as turmas carregarem
    }

    private async Task WaitForFirebase()
    {
        while (!FirebaseManager.IsReady)
            await Task.Delay(100);
    }

    private async Task CarregarTurmasDoFirestore()
    {
        turmaDropdown.ClearOptions();
        turmas.Clear();

        try
        {
            Debug.Log("Tentando carregar turmas...");

            QuerySnapshot snapshot = await FirebaseManager.Db
                .Collection("turmas")
                .GetSnapshotAsync();

            Debug.Log("Turmas encontradas: " + snapshot.Count);

            foreach (DocumentSnapshot doc in snapshot.Documents)
            {
                Debug.Log("Turma: " + doc.Id);
                turmas.Add(doc.Id);
            }

            if (turmas.Count == 0)
            {
                turmaDropdown.AddOptions(new List<string> { "Nenhuma turma cadastrada" });
                turmaDropdown.interactable = false;
            }
            else
            {
                turmaDropdown.interactable = true;
                turmaDropdown.AddOptions(new List<string>(turmas));
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao carregar turmas: " + e.Message);
        }
    }

    // Verifica se o nome/e-mail foi preenchido E se uma turma de verdade foi selecionada,
    // e deixa o botão Entrar claro (inativo) ou totalmente azul (ativo) de acordo
    private void AtualizarEstadoBotaoEntrar()
    {
        if (loginButton == null) return;

        bool nomePreenchido = emailInputField != null && !string.IsNullOrWhiteSpace(emailInputField.text);
        bool turmaSelecionada = turmas != null && turmas.Count > 0
            && turmaDropdown != null && turmaDropdown.value >= 0 && turmaDropdown.value < turmas.Count;

        bool pronto = nomePreenchido && turmaSelecionada;

        Image btnImg = loginButton.GetComponent<Image>();
        if (btnImg != null)
        {
            Color c = LoginButtonColor;
            c.a = pronto ? AlphaAtivo : AlphaInativo;
            btnImg.color = c;
        }
    }

    public async void OnLoginButtonClicked()
    {
        string input = emailInputField.text != null ? emailInputField.text.Trim() : "";

        if (string.IsNullOrEmpty(input))
        {
            feedbackText.text = "Por favor, digite seu nome.";
            feedbackText.gameObject.SetActive(true);
            return;
        }

        if (turmas == null || turmas.Count == 0)
        {
            feedbackText.text = "Nenhuma turma cadastrada. Peça ao professor para criar uma turma.";
            feedbackText.gameObject.SetActive(true);
            return;
        }

        feedbackText.gameObject.SetActive(false);

        string turmaSelecionada = turmas[turmaDropdown.value];

        PlayerPrefs.SetString("CurrentPlayer", input);
        PlayerPrefs.SetString("CurrentTurma", turmaSelecionada);
        PlayerPrefs.Save();

        try
        {
            DocumentReference docRef = FirebaseManager.Db
                .Collection("players")
                .Document(input);

            DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

            if (!snapshot.Exists)
            {
                await docRef.SetAsync(new Dictionary<string, object>
                {
                    { "playerName", input },
                    { "turma", turmaSelecionada },
                    { "mission1Score", -1 },
                    { "maxCombo", 0 },
                    { "mission1Answers", new List<bool>() },
                    { "mission1ChosenAnswers", new List<int>() }
                });
            }

            SceneManager.LoadScene(1);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Erro ao fazer login: " + e.Message);
        }
    }

    public void OnProfessorButtonClicked()
    {
        SceneManager.LoadScene("ProfessorLoginScene");
    }
}