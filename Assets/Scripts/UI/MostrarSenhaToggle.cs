using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Alterna entre mostrar a senha em texto normal ou escondida com pontinhos,
// e troca o ícone (olho aberto / olho riscado) de acordo.
public class MostrarSenhaToggle : MonoBehaviour
{
    [SerializeField] private TMP_InputField senhaInput;
    [SerializeField] private Image icone;
    [SerializeField] private Sprite iconeOlhoAberto;
    [SerializeField] private Sprite iconeOlhoFechado;

    private bool senhaVisivel = false;

    private void Start()
    {
        Button botao = GetComponent<Button>();
        if (botao != null) botao.onClick.AddListener(Alternar);
    }

    public void Alternar()
    {
        if (senhaInput == null) return;

        senhaVisivel = !senhaVisivel;
        senhaInput.contentType = senhaVisivel
            ? TMP_InputField.ContentType.Standard
            : TMP_InputField.ContentType.Password;

        // Força o campo a redesenhar o texto com o novo tipo de conteúdo
        senhaInput.ForceLabelUpdate();

        if (icone != null)
        {
            Sprite spriteCerto = senhaVisivel ? iconeOlhoFechado : iconeOlhoAberto;
            if (spriteCerto != null) icone.sprite = spriteCerto;
        }
    }
}