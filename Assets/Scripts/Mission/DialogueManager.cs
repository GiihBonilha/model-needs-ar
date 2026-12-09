using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class DialogueManager : MonoBehaviour
{
    [Header("Personagens")]
    [SerializeField] private Animator gerenteAnimator;
    [SerializeField] private Animator clienteAnimator;
    [SerializeField] private Animator botAnimator;

    [Header("Painel de Diálogo")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text characterNameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Image avatarImage;
    [SerializeField] private Sprite avatarGerente;
    [SerializeField] private Sprite avatarCliente;
    [SerializeField] private Sprite avatarBot;
    [SerializeField] private Button voltarButton;
    [SerializeField] private Transform dotsContainer;
    [SerializeField] private GameObject dotPrefab; // um circulinho — instanciado dinâmico, um por fala
    [SerializeField] private Color dotAtivo = new Color32(0x38, 0x8A, 0xF8, 0xFF);
    [SerializeField] private Color dotInativo = new Color32(0xD1, 0xD5, 0xDB, 0xFF);

    [Header("Painel de Feedback")]
    [SerializeField] private GameObject feedbackPanel;
    [SerializeField] private TMP_Text feedbackConsequenceText;
    [SerializeField] private TMP_Text feedbackExplanationText;
    [SerializeField] private Button nextStepButton;

    private List<DialogueLine> currentDialogues;
    private int currentDialogueIndex = 0;
    private System.Action onDialogueComplete;

    public void StartDialogue(List<DialogueLine> dialogues, System.Action onComplete, bool esconderVoltarNoInicio = false)
    {
        currentDialogues = dialogues;
        currentDialogueIndex = 0;
        onDialogueComplete = onComplete;
        esconderVoltarNestaFase = esconderVoltarNoInicio;

        dialoguePanel.SetActive(true);
        MontarBolinhas();
        ShowCurrentLine();
    }

    private bool esconderVoltarNestaFase = false;

    // Cria uma bolinha de progresso pra cada fala do diálogo atual
    private void MontarBolinhas()
    {
        if (dotsContainer == null || dotPrefab == null) return;

        foreach (Transform filho in dotsContainer)
            Destroy(filho.gameObject);

        for (int i = 0; i < currentDialogues.Count; i++)
        {
            GameObject dot = Instantiate(dotPrefab, dotsContainer);
            dot.SetActive(true); // o molde é desativado de propósito — o clone precisa ser reativado
        }
    }

    [SerializeField] private Sprite dotSpriteAtivo;
    [SerializeField] private Sprite dotSpriteInativo;
    private static readonly Color White = Color.white;

    private void AtualizarBolinhas()
    {
        if (dotsContainer == null) return;

        for (int i = 0; i < dotsContainer.childCount; i++)
        {
            Image dotImg = dotsContainer.GetChild(i).GetComponent<Image>();
            if (dotImg == null) continue;

            bool ehAtual = (i == currentDialogueIndex);
            if (dotSpriteAtivo != null && dotSpriteInativo != null)
            {
                dotImg.sprite = ehAtual ? dotSpriteAtivo : dotSpriteInativo;
                dotImg.color = White;
            }
            else
            {
                dotImg.color = ehAtual ? dotAtivo : dotInativo; // fallback enquanto as imagens não existem
            }
        }
    }

    private void ShowCurrentLine()
    {
        if (currentDialogueIndex >= currentDialogues.Count)
        {
            dialoguePanel.SetActive(false);
            onDialogueComplete?.Invoke();
            return;
        }

        DialogueLine line = currentDialogues[currentDialogueIndex];

        // Atualiza o nome do personagem e o texto
        characterNameText.text = GetCharacterName(line.character);
        dialogueText.text = line.text;

        // Troca o avatar de acordo com quem está falando
        if (avatarImage != null)
        {
            Sprite spriteEscolhido = line.character == CharacterType.Gerente ? avatarGerente
                : line.character == CharacterType.Cliente ? avatarCliente
                : avatarBot;
            if (spriteEscolhido != null) avatarImage.sprite = spriteEscolhido;
        }

        // Botão de voltar: escondido só na primeiríssima fala da missão, ou logo depois
        // de uma fase que teve pergunta — nos outros casos (troca de personagem sem
        // pergunta no meio), continua aparecendo mesmo na 1ª fala da fase nova
        if (voltarButton != null)
        {
            bool primeiraLinhaDaFase = (currentDialogueIndex == 0);
            voltarButton.gameObject.SetActive(!(primeiraLinhaDaFase && esconderVoltarNestaFase));
        }

        AtualizarBolinhas();

        // Ativa a animação de fala do personagem correto
        PlayTalkingAnimation(line.character);
    }

    public void OnContinueButtonClicked()
    {
        currentDialogueIndex++;
        ShowCurrentLine();
    }

    public void OnVoltarButtonClicked()
    {
        if (currentDialogueIndex <= 0) return;
        currentDialogueIndex--;
        ShowCurrentLine();
    }

    public void ShowFeedback(string consequence, string explanation, System.Action onComplete)
    {
        feedbackPanel.SetActive(true);
        feedbackConsequenceText.text = consequence;
        feedbackExplanationText.text = explanation;

        nextStepButton.onClick.RemoveAllListeners();
        nextStepButton.onClick.AddListener(() =>
        {
            feedbackPanel.SetActive(false);
            onComplete?.Invoke();
        });
    }

    private void PlayTalkingAnimation(CharacterType character)
    {
        // Para todos primeiro
        gerenteAnimator.ResetTrigger("PlayTalking");
        clienteAnimator.ResetTrigger("PlayTalking");
        botAnimator.ResetTrigger("PlayTalking");

        // Ativa o personagem correto
        switch (character)
        {
            case CharacterType.Gerente:
                gerenteAnimator.SetTrigger("PlayTalking");
                break;
            case CharacterType.Cliente:
                clienteAnimator.SetTrigger("PlayTalking");
                break;
            case CharacterType.Bot:
                botAnimator.SetTrigger("PlayTalking");
                break;
        }
    }

    public void PlayBotReaction(bool isCorrect)
    {
    botAnimator.ResetTrigger("PlayPositive");
    botAnimator.ResetTrigger("PlayNegative");
    
    if (isCorrect)
        botAnimator.SetTrigger("PlayPositive");
    else
        botAnimator.SetTrigger("PlayNegative");
    }

    private string GetCharacterName(CharacterType character)
    {
        switch (character)
        {
            case CharacterType.Gerente: return "Gerente";
            case CharacterType.Cliente: return "Cliente";
            case CharacterType.Bot: return "Bot Educacional";
            default: return "";
        }
    }
}