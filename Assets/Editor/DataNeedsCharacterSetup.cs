using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Ferramentas do Editor para montar os personagens do Data Needs.
/// Menu: RE4AI > Data Needs
///
/// 1) "Configurar animações da pasta selecionada"
///    Selecione no Project a pasta do personagem (ex.: Assets/Models/Characters/Marina).
///    Para cada .fbx NOVO da pasta (que ainda não é Humanoid), configura:
///      Rig = Humanoid, Avatar = Create From This Model,
///      Loop Time ligado para Idle / Talking / Listening (falar, ouvir e parado ficam em loop),
///      e renomeia o clipe para o nome do arquivo (ex.: Marina_Listening).
///    Arquivos que já eram Humanoid antes (ex.: Cliente_Idle, Bot_Talking do Model Needs)
///    NÃO são alterados, para não quebrar os Animators que já existem.
///
/// 2) "Criar ou atualizar Animator do personagem"
///    Com a mesma pasta selecionada, cria (ou completa) Assets/Animations/DataNeeds/<Pasta>_DataNeeds.controller:
///      um estado por animação da pasta, Idle como estado inicial,
///      um trigger "Play" + nome para cada estado (PlayTalking, PlayListening, PlayPreocupada...),
///      transição de qualquer estado (Any State) para cada animação pelo trigger,
///      e volta automática para Idle quando a animação termina.
///    Se o controller já existe, só ACRESCENTA o que falta (não apaga nada que você ajustou).
///    Os Animators do Model Needs (Assets/Animations/*.controller) não são tocados.
/// </summary>
public static class DataNeedsCharacterSetup
{
    const string Marker = "re4ai-dn";
    const string ControllerFolder = "Assets/Animations/DataNeeds";

    // Animações com estes nomes ficam em loop (o personagem repete enquanto estiver no estado)
    static readonly string[] LoopKeywords = { "idle", "talking", "listening", "walking", "parado", "falando", "ouvindo", "andando", "respirando" };

    // Estados que respondem ao trigger PlayTalking (o que o DialogueManager chama em cada fala)
    static readonly string[] TalkKeywords = { "talking", "falando" };

    // Estados de caminhada: ficam em loop até um script (EntradaPersonagem) trocar de estado
    static readonly string[] WalkKeywords = { "walking", "andando" };

    static bool IsIdle(string name) { var n = name.ToLowerInvariant(); return n.Contains("idle") || n.Contains("respirando"); }
    static bool Has(string name, string[] keys) { var n = name.ToLowerInvariant(); return keys.Any(k => n.Contains(k)); }

    [MenuItem("RE4AI/Data Needs/1. Configurar animações da pasta selecionada")]
    public static void ConfigureAnimations()
    {
        string folder = GetSelectedFolder();
        if (folder == null) return;

        int changed = 0, skipped = 0;
        foreach (string path in FindModelFiles(folder))
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            bool alreadyOurs = importer.userData == Marker;
            if (!alreadyOurs && importer.animationType == ModelImporterAnimationType.Human)
            {
                skipped++; // arquivo antigo, já configurado à mão: não mexe
                continue;
            }

            // 1ª passada: Humanoid com avatar próprio (igual aos personagens atuais)
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.userData = Marker;
            importer.SaveAndReimport();

            // 2ª passada: clipes (só depois do import existem os clipes padrão)
            string fileName = Path.GetFileNameWithoutExtension(path);
            bool isModelOnly = fileName.EndsWith("_Model");
            var clips = importer.defaultClipAnimations;
            if (!isModelOnly && clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].name = clips.Length == 1 ? fileName : fileName + "_" + i;
                    bool loop = LoopKeywords.Any(k => fileName.ToLowerInvariant().Contains(k));
                    clips[i].loopTime = loop;
                    // mantém o personagem no lugar (as animações do Mixamo às vezes andam um pouco)
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }

            Debug.Log($"[DataNeeds] Configurado: {path}");
            changed++;
        }

        EditorUtility.DisplayDialog("Data Needs",
            $"Pasta: {folder}\n\nConfigurados: {changed}\nIgnorados (já existiam antes): {skipped}\n\n" +
            "Detalhes no Console.", "OK");
    }

    [MenuItem("RE4AI/Data Needs/2. Criar ou atualizar Animator do personagem")]
    public static void CreateOrUpdateController()
    {
        string folder = GetSelectedFolder();
        if (folder == null) return;

        string character = Path.GetFileName(folder);
        // Pasta "DataNeeds" dentro do personagem (ex.: Gerente/DataNeeds): usa o nome do personagem
        if (string.Equals(character, "DataNeeds", System.StringComparison.OrdinalIgnoreCase))
            character = Path.GetFileName(Path.GetDirectoryName(folder));
        var clips = new List<AnimationClip>();
        foreach (string path in FindModelFiles(folder))
        {
            if (Path.GetFileNameWithoutExtension(path).EndsWith("_Model")) continue; // o modelo em T-pose não é animação
            clips.AddRange(AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")));
        }

        if (clips.Count == 0)
        {
            EditorUtility.DisplayDialog("Data Needs",
                $"Nenhuma animação encontrada em {folder}.\n\nImporte os .fbx do Mixamo para essa pasta e rode o passo 1 antes.", "OK");
            return;
        }

        EnsureFolder(ControllerFolder);
        string controllerPath = $"{ControllerFolder}/{character}_DataNeeds.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var sm = controller.layers[0].stateMachine;

        // Idle primeiro, para virar o estado inicial
        clips = clips.OrderByDescending(c => IsIdle(StateName(c, character))).ToList();

        AnimatorState idle = sm.states.Select(s => s.state)
            .FirstOrDefault(s => IsIdle(s.name));

        int added = 0;
        foreach (var clip in clips)
        {
            string stateName = StateName(clip, character);
            var existing = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
            if (existing != null) continue;

            var state = sm.AddState(stateName);
            state.motion = clip;
            added++;

            if (IsIdle(stateName))
            {
                if (idle == null) idle = state;
                sm.defaultState = idle;
                continue;
            }

            string trigger = Has(stateName, TalkKeywords) ? "PlayTalking" : "Play" + stateName;
            if (!controller.parameters.Any(p => p.name == trigger))
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            var enter = sm.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0, trigger);
            enter.hasExitTime = false;
            enter.duration = 0.25f;
            enter.canTransitionToSelf = false;

            if (idle != null && !Has(stateName, WalkKeywords))
            {
                var back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 1f;
                back.duration = 0.25f;
            }
        }

        if (idle == null)
            Debug.LogWarning($"[DataNeeds] {character}: nenhuma animação com 'Idle' no nome. Baixe uma Idle do Mixamo para o personagem ficar parado entre as falas.");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        EditorGUIUtility.PingObject(controller);

        string triggers = string.Join(", ", controller.parameters.Select(p => p.name));
        EditorUtility.DisplayDialog("Data Needs",
            $"Animator: {controllerPath}\n\nEstados novos: {added}\nTriggers: {triggers}", "OK");
    }

    // "Marina_Listening" -> "Listening"; "mixamo.com" -> nome do arquivo
    static string StateName(AnimationClip clip, string character)
    {
        string n = clip.name;
        if (n == "mixamo.com")
            n = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(clip));
        if (n.StartsWith(character + "_")) n = n.Substring(character.Length + 1);
        return n.Replace(" ", "");
    }

    static IEnumerable<string> FindModelFiles(string folder)
    {
        return AssetDatabase.FindAssets("t:Model", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == folder) // só a pasta, sem subpastas
            .Where(p => p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            .Distinct();
    }

    static string GetSelectedFolder()
    {
        var obj = Selection.activeObject;
        string path = obj != null ? AssetDatabase.GetAssetPath(obj) : null;
        if (!string.IsNullOrEmpty(path) && !AssetDatabase.IsValidFolder(path))
            path = Path.GetDirectoryName(path).Replace('\\', '/'); // selecionou um arquivo: usa a pasta dele

        if (string.IsNullOrEmpty(path) || !AssetDatabase.IsValidFolder(path))
        {
            EditorUtility.DisplayDialog("Data Needs",
                "Selecione no Project a pasta do personagem (ex.: Assets/Models/Characters/Marina) e rode de novo.", "OK");
            return null;
        }
        return path;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
