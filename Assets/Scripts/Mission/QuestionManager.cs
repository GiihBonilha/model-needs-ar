using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class QuestionManager : MonoBehaviour
{
    [Header("Painel de Perguntas")]
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text questionProgressText; // "Pergunta X de Y"
    [SerializeField] private List<Button> answerButtons;
    [SerializeField] private List<TMP_Text> answerTexts;
    [SerializeField] private List<Image> answerImages;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Image confirmButtonImage;

    [Header("Layout dinâmico do card")]
    [SerializeField] private RectTransform answerContainerRT;

    // Precisam ficar em sincronia com os valores usados no ARSceneBuilder (RebuildQuestion)
    private const float TopContentHeight = 240f;   // distância do topo do card até o topo do container de alternativas
    private const float AnswerItemHeight = 100f;
    private const float AnswerSpacing = 20f;
    private const float GapToButton = 105f;        // espaço entre a última alternativa e o botão de confirmar
    private const float ConfirmButtonHeight = 96f;
    private const float ConfirmButtonBottomMargin = 40f;

    [Header("Sprites - Alternativas")]
    [SerializeField] private Sprite spriteOpcaoDefault;
    [SerializeField] private Sprite spriteOpcaoSelecionada;
    [SerializeField] private Sprite spriteOpcaoCerto;
    [SerializeField] private Sprite spriteOpcaoErrado;

    [Header("Sprites - Botão Confirmar")]
    [SerializeField] private Sprite spriteBtnInativo;
    [SerializeField] private Sprite spriteBtnSelecionado;
    [SerializeField] private Sprite spriteBtnCerto;
    [SerializeField] private Sprite spriteBtnErrado;

    private Question currentQuestion;
    private System.Action<AnswerOption> onAnswerSelected;
    private int selectedIndex = -1;
    private bool respondida = false;

    public void ShowQuestion(Question question, System.Action<AnswerOption> onAnswer, int questionNumber, int questionTotal)
    {
        currentQuestion = question;
        onAnswerSelected = onAnswer;
        selectedIndex = -1;
        respondida = false;

        questionText.text = question.questionText;
        if (questionProgressText != null)
            questionProgressText.text = $"Pergunta {questionNumber} de {questionTotal}";

        int activeCount = Mathf.Min(answerButtons.Count, question.answers.Count);

        for (int i = 0; i < answerButtons.Count; i++)
        {
            if (i < question.answers.Count)
            {
                int index = i;
                answerTexts[i].text = question.answers[i].text;
                answerButtons[i].gameObject.SetActive(true);
                answerButtons[i].interactable = true;

                if (answerImages != null && i < answerImages.Count && spriteOpcaoDefault != null)
                    answerImages[i].sprite = spriteOpcaoDefault;

                answerButtons[i].onClick.RemoveAllListeners();
                answerButtons[i].onClick.AddListener(() => OnAnswerClicked(index));
            }
            else
            {
                answerButtons[i].gameObject.SetActive(false);
            }
        }

        // Botão de confirmar começa desativado, no estado "inativo"
        if (confirmButtonImage != null && spriteBtnInativo != null)
            confirmButtonImage.sprite = spriteBtnInativo;

        if (confirmButton != null)
        {
            confirmButton.interactable = false;
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        ResizeCard(activeCount);

        questionPanel.SetActive(true);
    }

    private void ResizeCard(int activeCount)
    {
        if (activeCount <= 0) return;

        float containerHeight = activeCount * AnswerItemHeight + (activeCount - 1) * AnswerSpacing;
        float panelHeight = TopContentHeight + containerHeight + GapToButton + ConfirmButtonBottomMargin + ConfirmButtonHeight;

        if (answerContainerRT != null)
        {
            Vector2 sd = answerContainerRT.sizeDelta;
            sd.y = containerHeight;
            answerContainerRT.sizeDelta = sd;
        }

        RectTransform panelRT = questionPanel.GetComponent<RectTransform>();
        if (panelRT != null)
        {
            Vector2 sd = panelRT.sizeDelta;
            sd.y = panelHeight;
            panelRT.sizeDelta = sd;
        }
    }

    private void OnAnswerClicked(int index)
    {
        if (respondida) return; // depois de confirmar, não dá mais pra trocar de alternativa

        selectedIndex = index;

        for (int i = 0; i < answerImages.Count; i++)
        {
            if (!answerButtons[i].gameObject.activeSelf) continue;

            bool isSelected = (i == index);
            answerImages[i].sprite = isSelected ? spriteOpcaoSelecionada : spriteOpcaoDefault;
        }

        if (confirmButtonImage != null && spriteBtnSelecionado != null)
            confirmButtonImage.sprite = spriteBtnSelecionado;

        if (confirmButton != null)
            confirmButton.interactable = true;
    }

    private void OnConfirmClicked()
    {
        // Segundo clique no mesmo botão (já respondida) = "Continuar", avança o fluxo
        if (respondida)
        {
            ProceedAfterAnswer();
            return;
        }

        respondida = true;
        bool isCorrect = (selectedIndex == currentQuestion.correctAnswerIndex);

        if (answerImages != null && selectedIndex >= 0 && selectedIndex < answerImages.Count)
            answerImages[selectedIndex].sprite = isCorrect ? spriteOpcaoCerto : spriteOpcaoErrado;

        if (confirmButtonImage != null)
            confirmButtonImage.sprite = isCorrect ? spriteBtnCerto : spriteBtnErrado;

        // Trava as outras alternativas — a escolha já foi feita
        for (int i = 0; i < answerButtons.Count; i++)
            answerButtons[i].interactable = false;
    }

    private void ProceedAfterAnswer()
    {
        questionPanel.SetActive(false);

        AnswerOption selected = currentQuestion.answers[selectedIndex];
        bool isCorrect = (selectedIndex == currentQuestion.correctAnswerIndex);

        ScoreManager.Instance.RegisterAnswer(isCorrect, selectedIndex);
        onAnswerSelected?.Invoke(selected);
    }
}