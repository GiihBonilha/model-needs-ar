using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Liga o Data Needs nas cenas que já existem, sem editar os arquivos .unity:
    /// - ARScene_DataNeeds: adiciona o DataNeedsMeetingController.
    /// - MissionScene: transforma o card da Missão 2 no Data Needs (liberado sem concluir o Model Needs).
    /// - AdminScene: adiciona o botão "Data Needs" com a lista de sessões por código do aluno.
    /// </summary>
    public static class DataNeedsBootstrap
    {
        static string syncedPlayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); // cena inicial (ex.: Play direto na cena)
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            switch (scene.name)
            {
                case DataNeedsMeetingController.SceneName:
                    if (Object.FindObjectOfType<DataNeedsMeetingController>() == null)
                        new GameObject("DataNeedsMeeting").AddComponent<DataNeedsMeetingController>();
                    break;
                case DataNeedsIntroController.SceneName:
                    if (Object.FindObjectOfType<DataNeedsIntroController>() == null)
                        new GameObject("DataNeedsIntro").AddComponent<DataNeedsIntroController>();
                    break;
                case DataNeedsQuizController.SceneName:
                    if (Object.FindObjectOfType<DataNeedsQuizController>() == null)
                        new GameObject("DataNeedsQuiz").AddComponent<DataNeedsQuizController>();
                    break;
                case "MissionScene":
                    new GameObject("DataNeedsMissionCard").AddComponent<DataNeedsMissionCard>();
                    break;
                case "AdminScene":
                    new GameObject("DataNeedsAdminPanel").AddComponent<DataNeedsAdminPanel>();
                    break;
            }
            if (scene.name != "LoginScene" && scene.name != "ProfessorLoginScene" && scene.name != "AdminScene")
            {
                // Depois do login, garante o código anônimo do aluno (P-####) assim que houver jogador
                var player = PlayerPrefs.GetString("CurrentPlayer", "");
                if (!string.IsNullOrEmpty(player) && syncedPlayer != player)
                {
                    syncedPlayer = player; // uma vez por jogador a cada abertura do app
                    _ = EnsureCodeLater(player);
                }
            }
        }

        static async Task EnsureCodeLater(string player)
        {
            while (!FirebaseManager.IsReady) await Task.Delay(200);
            try { await ParticipantCode.EnsureAsync(player); }
            catch (System.Exception e) { Debug.LogWarning("[DataNeeds] Código do aluno: " + e.Message); }
        }
    }

    /// <summary>Card da Missão 2 na MissionScene.</summary>
    public class DataNeedsMissionCard : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            yield return null; // deixa o MissionsManager montar a lista primeiro
            var card = FindDeep("Mission2Card");
            if (card == null) { Debug.LogWarning("[DataNeeds] Mission2Card não encontrado na MissionScene."); yield break; }

            DataNeedsContentLoader.EnsureLoaded();
            var d = DataNeedsContentLoader.Module?.details;
            SetText(card, "NomeMissao", d != null && !string.IsNullOrEmpty(d.title) ? d.title : "Data Needs");
            SetText(card, "Descricao", d != null && !string.IsNullOrEmpty(d.cardDescription) ? d.cardDescription
                : "Converse com o cliente e a cientista de dados para descobrir quais dados o sistema precisa.");

            var player = PlayerPrefs.GetString("CurrentPlayer", "");
            var saved = DataNeedsSessionStore.LoadSaved();
            bool done = saved != null && saved.status == SessionStatus.Completed && saved.playerKey == player;
            bool inProgress = saved != null && saved.status == SessionStatus.InProgress && saved.playerKey == player;
            SetBadge(card, done ? "Concluído" : inProgress ? "Em andamento" : "Nova", done);

            var target = card.GetComponent<Image>() ?? card.GetComponentInChildren<Image>();
            var btn = card.GetComponent<Button>();
            if (btn == null)
            {
                btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.ColorTint;
                if (target != null) btn.targetGraphic = target;
            }
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SceneManager.LoadScene(DataNeedsIntroController.SceneName));
        }

        static Transform FindDeep(string name) =>
            FindObjectsOfType<Transform>(true).FirstOrDefault(t => t.name == name && t.gameObject.scene.IsValid());

        static Transform FindChild(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        static void SetText(Transform card, string child, string text)
        {
            var t = FindChild(card, child);
            var tmp = t != null ? t.GetComponent<TMP_Text>() : null;
            if (tmp != null) tmp.text = text;
        }

        static void SetBadge(Transform card, string text, bool done)
        {
            var badge = FindChild(card, "EmBreveBadge");
            if (badge == null) return;
            var img = badge.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = DNUI.Rounded(24);
                img.type = Image.Type.Sliced;
                img.color = done ? DNUI.GreenLight : DNUI.BlueLight;
            }
            var icon = FindChild(badge, "BadgeIcon");
            if (icon != null) icon.gameObject.SetActive(false);
            var label = FindChild(badge, "BadgeText");
            var tmp = label != null ? label.GetComponent<TMP_Text>() : null;
            if (tmp != null)
            {
                tmp.text = text;
                tmp.color = done ? DNUI.GreenText : DNUI.Blue;
            }
        }
    }
}

