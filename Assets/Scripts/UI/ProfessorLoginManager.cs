using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class ProfessorLoginManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField senhaInput;
    [SerializeField] private GameObject erroText;
    [SerializeField] private Button entrarButton;

    private void Start()
    {
        if (erroText != null)
            erroText.SetActive(false);

        if (senhaInput != null)
            senhaInput.onValueChanged.AddListener(delegate { AtualizarEstadoBotaoEntrar(); });

        AtualizarEstadoBotaoEntrar();
    }

    private void AtualizarEstadoBotaoEntrar()
    {
        if (entrarButton == null) return;

        bool preenchido = !string.IsNullOrEmpty(senhaInput.text);
        entrarButton.interactable = preenchido;

        Image img = entrarButton.GetComponent<Image>();
        if (img != null)
        {
            Color cor = img.color;
            cor.a = preenchido ? 1f : 0.3f;
            img.color = cor;
        }
    }

    public void OnEntrarButtonClicked()
    {
        string senha = PlayerPrefs.GetString("ProfessorSenha", "1234");

        if (senhaInput.text == senha)
        {
            erroText.SetActive(false);
            SceneManager.LoadScene("AdminScene");
        }
        else
        {
            erroText.SetActive(true);
        }
    }

    public void OnVoltarButtonClicked()
    {
        SceneManager.LoadScene("LoginScene");
    }
}