using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class TurmaItemPrefabBuilder
{
    private static readonly Color TextDark = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray = new Color32(0x6B, 0x72, 0x80, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const string PrefabPath = "Assets/Resources/TurmaItem.prefab";

    [MenuItem("Tools/Admin Screen/Rebuild Turma Item Prefab")]
    public static void Rebuild()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null)
        {
            Debug.LogError("Não encontrei " + PrefabPath);
            return;
        }

        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();
        Transform root = prefabRoot.transform;

        LayoutElement rootLE = prefabRoot.GetComponent<LayoutElement>();
        if (rootLE == null) rootLE = prefabRoot.AddComponent<LayoutElement>();
        rootLE.preferredHeight = 90f;
        rootLE.minHeight = 90f;

        // ---------- Nome da turma (esquerda) ----------
        Transform nomeT = root.Find("NomeTurmaText");
        if (nomeT != null)
        {
            RectTransform nomeRT = nomeT.GetComponent<RectTransform>();
            nomeRT.anchorMin = new Vector2(0f, 0.5f);
            nomeRT.anchorMax = new Vector2(0f, 0.5f);
            nomeRT.pivot = new Vector2(0f, 0.5f);
            nomeRT.sizeDelta = new Vector2(260f, 60f);
            nomeRT.anchoredPosition = new Vector2(0f, 0f);
            TMP_Text nomeTxt = nomeT.GetComponent<TMP_Text>();
            nomeTxt.color = TextDark;
            nomeTxt.fontSize = 28;
            nomeTxt.alignment = TextAlignmentOptions.MidlineLeft;
        }

        // ---------- "Ver ranking" (ícone + texto) ----------
        Transform verRankingT = root.Find("BotaoVerRanking");
        if (verRankingT != null)
        {
            RectTransform verRankingRT = verRankingT.GetComponent<RectTransform>();
            verRankingRT.anchorMin = new Vector2(0f, 0.5f);
            verRankingRT.anchorMax = new Vector2(0f, 0.5f);
            verRankingRT.pivot = new Vector2(0f, 0.5f);
            verRankingRT.sizeDelta = new Vector2(220f, 50f);
            verRankingRT.anchoredPosition = new Vector2(300f, 0f);

            Image verRankingImg = verRankingT.GetComponent<Image>();
            if (verRankingImg != null) verRankingImg.color = new Color(0, 0, 0, 0);

            HorizontalLayoutGroup vrLayout = verRankingT.GetComponent<HorizontalLayoutGroup>();
            if (vrLayout == null) vrLayout = verRankingT.gameObject.AddComponent<HorizontalLayoutGroup>();
            vrLayout.childAlignment = TextAnchor.MiddleLeft;
            vrLayout.spacing = 8;
            vrLayout.childControlWidth = true;
            vrLayout.childControlHeight = true;
            vrLayout.childForceExpandWidth = false;
            vrLayout.childForceExpandHeight = false;

            GameObject vrIcone = GetOrCreate(verRankingT, "Icone", typeof(Image));
            vrIcone.transform.SetAsFirstSibling();
            Image vrIconeImg = vrIcone.GetComponent<Image>();
            ApplySprite(vrIconeImg, "icon-rank-result");
            vrIconeImg.color = TextDark;
            vrIconeImg.type = Image.Type.Simple;
            LayoutElement vrIconeLE = vrIcone.GetComponent<LayoutElement>();
            if (vrIconeLE == null) vrIconeLE = vrIcone.AddComponent<LayoutElement>();
            vrIconeLE.preferredWidth = 28f;
            vrIconeLE.preferredHeight = 28f;

            // Some com o "Text (TMP)" original que já vinha dentro do botão — era ele
            // que estava duplicando com o texto novo
            Transform vrTextoAntigo = verRankingT.Find("Text (TMP)");
            if (vrTextoAntigo != null) Object.DestroyImmediate(vrTextoAntigo.gameObject);

            GameObject vrTexto = GetOrCreate(verRankingT, "Texto", typeof(TextMeshProUGUI));
            TMP_Text vrTxt = vrTexto.GetComponent<TMP_Text>();
            vrTxt.text = "Ver ranking";
            vrTxt.color = TextDark;
            vrTxt.fontSize = 24;
        }

        // ---------- "Deletar" (ícone + texto) ----------
        Transform deletarT = root.Find("BotaoDeletarTurma");
        if (deletarT != null)
        {
            RectTransform deletarRT = deletarT.GetComponent<RectTransform>();
            deletarRT.anchorMin = new Vector2(0f, 0.5f);
            deletarRT.anchorMax = new Vector2(0f, 0.5f);
            deletarRT.pivot = new Vector2(0f, 0.5f);
            deletarRT.sizeDelta = new Vector2(170f, 50f);
            deletarRT.anchoredPosition = new Vector2(540f, 0f);

            Image deletarImg = deletarT.GetComponent<Image>();
            if (deletarImg != null) deletarImg.color = new Color(0, 0, 0, 0);

            HorizontalLayoutGroup delLayout = deletarT.GetComponent<HorizontalLayoutGroup>();
            if (delLayout == null) delLayout = deletarT.gameObject.AddComponent<HorizontalLayoutGroup>();
            delLayout.childAlignment = TextAnchor.MiddleLeft;
            delLayout.spacing = 8;
            delLayout.childControlWidth = true;
            delLayout.childControlHeight = true;
            delLayout.childForceExpandWidth = false;
            delLayout.childForceExpandHeight = false;

            GameObject delIcone = GetOrCreate(deletarT, "Icone", typeof(Image));
            delIcone.transform.SetAsFirstSibling();
            Image delIconeImg = delIcone.GetComponent<Image>();
            ApplySprite(delIconeImg, "icon-delete");
            delIconeImg.color = TextDark;
            delIconeImg.type = Image.Type.Simple;
            LayoutElement delIconeLE = delIcone.GetComponent<LayoutElement>();
            if (delIconeLE == null) delIconeLE = delIcone.AddComponent<LayoutElement>();
            delIconeLE.preferredWidth = 28f;
            delIconeLE.preferredHeight = 28f;

            // Mesma limpeza pro botão Deletar
            Transform delTextoAntigo = deletarT.Find("Text (TMP)");
            if (delTextoAntigo != null) Object.DestroyImmediate(delTextoAntigo.gameObject);

            GameObject delTexto = GetOrCreate(deletarT, "Texto", typeof(TextMeshProUGUI));
            TMP_Text delTxt = delTexto.GetComponent<TMP_Text>();
            delTxt.text = "Deletar";
            delTxt.color = TextDark;
            delTxt.fontSize = 24;
        }

        if (instrumentSans != null)
        {
            foreach (TMP_Text t in prefabRoot.GetComponentsInChildren<TMP_Text>(true)) t.font = instrumentSans;
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
        Debug.Log("TurmaItem.prefab reconstruído com sucesso!");
    }

    private static GameObject GetOrCreate(Transform parent, string name, params System.Type[] components)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.gameObject;

        System.Type[] all = new System.Type[components.Length + 1];
        all[0] = typeof(RectTransform);
        components.CopyTo(all, 1);

        GameObject go = new GameObject(name, all);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static bool ApplySprite(Image img, string fileName)
    {
        string path = IconsPath + fileName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) return false;

        img.sprite = sprite;
        img.type = Image.Type.Simple;
        return true;
    }

    private static TMP_FontAsset LoadInstrumentSansFont()
    {
        string[] guidsRegular = AssetDatabase.FindAssets("Instrument Regular t:TMP_FontAsset");
        if (guidsRegular.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guidsRegular[0]));

        string[] guids = AssetDatabase.FindAssets("Instrument t:TMP_FontAsset");
        if (guids.Length == 0) return null;

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }
}