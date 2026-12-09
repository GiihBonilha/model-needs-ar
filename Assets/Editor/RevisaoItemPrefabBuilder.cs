using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using System.IO;

public class RevisaoItemPrefabBuilder
{
    private static readonly Color White      = Color.white;
    private static readonly Color TextDark   = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color TextGray   = new Color32(0x6B, 0x72, 0x80, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const string RevisaoItemPath = "Assets/Resources/RevisaoItem.prefab";
    private const string OpcaoItemPath = "Assets/Resources/OpcaoItem.prefab";

    [MenuItem("Tools/Revisao Screen/Rebuild Item Prefabs")]
    public static void Rebuild()
    {
        RebuildRevisaoItem();
        RebuildOpcaoItem();
        AssetDatabase.SaveAssets();
        Debug.Log("RevisaoItem.prefab e OpcaoItem.prefab reconstruídos com sucesso!");
    }

    // ---------- Cabeçalho da pergunta: "Pergunta N de 5" + texto da pergunta ----------
    private static void RebuildRevisaoItem()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(RevisaoItemPath);
        if (prefabRoot == null)
        {
            Debug.LogError("Não encontrei " + RevisaoItemPath);
            return;
        }

        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();
        Transform root = prefabRoot.transform;

        // Textos antigos (StatusText, RespostaAlunoText, RespostaCorretaText) não são mais
        // usados nesse objeto — a resposta em si agora é feita pelo OpcaoItem, gerado à parte
        DesativarSeExistir(root, "StatusText");
        DesativarSeExistir(root, "RespostaAlunoText");
        DesativarSeExistir(root, "RespostaCorretaText");

        // Removido o LayoutElement fixo daqui — ele "brigava" com o ContentSizeFitter
        // (que calcula a altura de verdade baseado no conteúdo). Sem ele, o cálculo
        // automático passa a mandar de verdade.
        LayoutElement rootLE = prefabRoot.GetComponent<LayoutElement>();
        if (rootLE != null) Object.DestroyImmediate(rootLE);

        VerticalLayoutGroup rootLayout = prefabRoot.GetComponent<VerticalLayoutGroup>();
        if (rootLayout == null) rootLayout = prefabRoot.AddComponent<VerticalLayoutGroup>();
        rootLayout.childControlWidth = true;
        rootLayout.childControlHeight = true;
        rootLayout.childForceExpandWidth = true;
        rootLayout.childForceExpandHeight = false;
        rootLayout.spacing = 8;

        ContentSizeFitter rootFitter = prefabRoot.GetComponent<ContentSizeFitter>();
        if (rootFitter == null) rootFitter = prefabRoot.AddComponent<ContentSizeFitter>();
        rootFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Label pequeno "Pergunta N de 5"
        GameObject labelGO = GetOrCreate(root, "PerguntaLabel", typeof(TextMeshProUGUI));
        labelGO.transform.SetSiblingIndex(0); // sempre primeiro
        LayoutElement labelLE = labelGO.GetComponent<LayoutElement>();
        if (labelLE == null) labelLE = labelGO.AddComponent<LayoutElement>();
        labelLE.preferredHeight = 32f;
        TMP_Text labelTxt = labelGO.GetComponent<TMP_Text>();
        labelTxt.color = TextGray;
        labelTxt.fontSize = 22;
        labelTxt.alignment = TextAlignmentOptions.TopLeft;

        // Texto da pergunta em si (bold)
        Transform perguntaT = root.Find("PerguntaText");
        GameObject perguntaGO = perguntaT != null ? perguntaT.gameObject : GetOrCreate(root, "PerguntaText", typeof(TextMeshProUGUI));
        perguntaGO.transform.SetSiblingIndex(1); // sempre logo depois do label
        LayoutElement perguntaLE = perguntaGO.GetComponent<LayoutElement>();
        if (perguntaLE == null) perguntaLE = perguntaGO.AddComponent<LayoutElement>();
        perguntaLE.preferredHeight = 60f;
        TMP_Text perguntaTxt = perguntaGO.GetComponent<TMP_Text>();
        perguntaTxt.color = TextDark;
        perguntaTxt.fontStyle = FontStyles.Bold;
        perguntaTxt.fontSize = 28;
        perguntaTxt.alignment = TextAlignmentOptions.TopLeft;
        perguntaTxt.enableWordWrapping = true;

        // Container vazio onde o RevisaoManager.cs vai colocar uma OpcaoItem por opção
        GameObject opcoesContainer = GetOrCreate(root, "OpcoesContainer", typeof(VerticalLayoutGroup));
        opcoesContainer.transform.SetSiblingIndex(2); // sempre por último
        VerticalLayoutGroup opcoesLayout = opcoesContainer.GetComponent<VerticalLayoutGroup>();
        opcoesLayout.spacing = 24; // mais espaço entre as opções
        opcoesLayout.childControlWidth = true;
        opcoesLayout.childControlHeight = true;
        opcoesLayout.childForceExpandWidth = true;
        opcoesLayout.childForceExpandHeight = false;
        ContentSizeFitter opcoesFitter = opcoesContainer.GetComponent<ContentSizeFitter>();
        if (opcoesFitter == null) opcoesFitter = opcoesContainer.AddComponent<ContentSizeFitter>();
        opcoesFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Mesmo problema do rootLE: LayoutElement com altura fixa brigando com o
        // ContentSizeFitter — remove, deixa só o flexibleWidth (isso não afeta altura)
        LayoutElement opcoesLE = opcoesContainer.GetComponent<LayoutElement>();
        if (opcoesLE == null) opcoesLE = opcoesContainer.AddComponent<LayoutElement>();
        opcoesLE.flexibleWidth = 1f;
        opcoesLE.preferredHeight = -1f; // -1 = "não force nada, deixa o ContentSizeFitter decidir"

        if (instrumentSans != null)
        {
            foreach (TMP_Text t in prefabRoot.GetComponentsInChildren<TMP_Text>(true)) t.font = instrumentSans;
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, RevisaoItemPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
    }

    // ---------- Uma linha de opção: fundo pronto (com ícone/check já dentro) + texto ----------
    private static void RebuildOpcaoItem()
    {
        GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(OpcaoItemPath);
        GameObject raiz;

        if (existente != null)
        {
            raiz = PrefabUtility.LoadPrefabContents(OpcaoItemPath);
        }
        else
        {
            // Cria o prefab do zero, já que ele ainda não existe
            raiz = new GameObject("OpcaoItem", typeof(RectTransform), typeof(Image));
        }

        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();
        RectTransform raizRT = raiz.GetComponent<RectTransform>();
        LayoutElement raizLE = raiz.GetComponent<LayoutElement>();
        if (raizLE == null) raizLE = raiz.AddComponent<LayoutElement>();
        raizLE.preferredHeight = 120f;

        // Sobra da versão anterior: bolinha de rádio e o check separado não são mais
        // necessários — o fundo novo (questao-opcao-default/certo/errado) já vem com
        // o ícone certo desenhado dentro da própria imagem
        Transform radioAntigoT = raiz.transform.Find("Radio");
        if (radioAntigoT != null) Object.DestroyImmediate(radioAntigoT.gameObject);
        Transform checkAntigoT = raiz.transform.Find("CheckIcone");
        if (checkAntigoT != null) Object.DestroyImmediate(checkAntigoT.gameObject);

        // Sobra de um HorizontalLayoutGroup de quando tinha Radio+Texto+Check lado a lado —
        // agora o texto é posicionado direto por âncora, não precisa mais desse layout
        HorizontalLayoutGroup layoutAntigo = raiz.GetComponent<HorizontalLayoutGroup>();
        if (layoutAntigo != null) Object.DestroyImmediate(layoutAntigo);

        Image raizImg = raiz.GetComponent<Image>();
        ApplySprite(raizImg, "questao-opcao-default"); // estado neutro por padrão — RevisaoManager.cs troca em tempo real
        raizImg.type = Image.Type.Simple;
        raizImg.color = White;

        // Texto da opção — âncora esticada, com margem à esquerda pro ícone que já
        // vem desenhado dentro da imagem de fundo (mesma lógica do QuestionPanel da RA)
        GameObject texto = GetOrCreate(raiz.transform, "OpcaoText", typeof(TextMeshProUGUI));
        RectTransform textoRT = texto.GetComponent<RectTransform>();
        textoRT.anchorMin = Vector2.zero;
        textoRT.anchorMax = Vector2.one;
        textoRT.offsetMin = new Vector2(96f, 0f);
        textoRT.offsetMax = new Vector2(-32f, 0f);
        TMP_Text opcaoTxt = texto.GetComponent<TMP_Text>();
        opcaoTxt.color = TextDark;
        opcaoTxt.fontSize = 26;
        opcaoTxt.alignment = TextAlignmentOptions.MidlineLeft;
        opcaoTxt.enableWordWrapping = true;

        if (instrumentSans != null)
        {
            foreach (TMP_Text t in raiz.GetComponentsInChildren<TMP_Text>(true)) t.font = instrumentSans;
        }

        if (existente != null)
        {
            PrefabUtility.SaveAsPrefabAsset(raiz, OpcaoItemPath);
            PrefabUtility.UnloadPrefabContents(raiz);
        }
        else
        {
            string dir = Path.GetDirectoryName(OpcaoItemPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            PrefabUtility.SaveAsPrefabAsset(raiz, OpcaoItemPath);
            Object.DestroyImmediate(raiz);
        }
    }

    private static void DesativarSeExistir(Transform pai, string nome)
    {
        Transform t = pai.Find(nome);
        if (t != null) t.gameObject.SetActive(false);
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
        img.type = Image.Type.Sliced;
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