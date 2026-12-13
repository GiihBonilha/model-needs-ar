using System.Collections;
using UnityEngine;

/// <summary>
/// OPCIONAL (Data Needs): faz o personagem entrar na sala andando e sentar na cadeira
/// quando a sala aparece em cima do marcador.
///
/// Como usar:
///   1. Dentro do ARSceneRoot, crie dois objetos vazios por personagem:
///      - "Entrada_X": onde ele aparece (porta da sala).
///      - "Cadeira_X": em pé na frente da cadeira, DE COSTAS para ela (a seta azul, Z, apontando para a mesa).
///   2. Adicione este componente no personagem e arraste o Animator e os dois pontos.
///   3. O Animator precisa ter os estados com os nomes abaixo (criados pelo menu RE4AI > Data Needs).
///
/// Sem "Ponto De Entrada" preenchido, o personagem já começa sentado.
/// </summary>
public class EntradaPersonagem : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Transform pontoDeEntrada;
    [SerializeField] private Transform pontoDaCadeira;

    [Tooltip("Segundos esperando antes de começar a andar (use valores diferentes para os personagens não entrarem juntos).")]
    [SerializeField] private float atrasoInicial = 0f;
    [Tooltip("Segundos que leva para ir da entrada até a cadeira.")]
    [SerializeField] private float duracaoCaminhada = 3f;
    [Tooltip("Segundos para virar de costas para a cadeira antes de sentar.")]
    [SerializeField] private float duracaoVirada = 0.5f;

    [Header("Nomes dos estados no Animator")]
    [SerializeField] private string estadoAndando = "Andando";
    [SerializeField] private string estadoSentando = "Sentando";
    [SerializeField] private string estadoSentado = "SentadoIdle";

    /// <summary>true quando o personagem já está sentado (dá para esperar isso antes de começar a reunião).</summary>
    public bool Terminou { get; private set; }

    private void OnEnable()
    {
        // Roda quando o ARSceneRoot é ligado (marcador encontrado)
        StartCoroutine(Entrar());
    }

    private IEnumerator Entrar()
    {
        Terminou = false;

        if (pontoDeEntrada == null || pontoDaCadeira == null)
        {
            if (pontoDaCadeira != null) PosicionarNa(pontoDaCadeira);
            TocarEstado(estadoSentado, 0f);
            Terminou = true;
            yield break;
        }

        // Fica escondido na porta durante o atraso
        PosicionarNa(pontoDeEntrada);
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (atrasoInicial > 0f)
        {
            SetVisivel(renderers, false);
            yield return new WaitForSeconds(atrasoInicial);
            SetVisivel(renderers, true);
        }

        // Andando até a frente da cadeira, olhando para onde vai
        TocarEstado(estadoAndando, 0.1f);
        Vector3 inicio = pontoDeEntrada.position;
        Vector3 fim = pontoDaCadeira.position;
        Vector3 cima = transform.parent != null ? transform.parent.up : Vector3.up;
        Vector3 direcao = Vector3.ProjectOnPlane(fim - inicio, cima);
        if (direcao.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direcao, cima);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duracaoCaminhada);
            transform.position = Vector3.Lerp(inicio, fim, t);
            yield return null;
        }

        // Vira de costas para a cadeira
        Quaternion rotInicial = transform.rotation;
        float v = 0f;
        while (v < 1f)
        {
            v += Time.deltaTime / Mathf.Max(0.01f, duracaoVirada);
            transform.rotation = Quaternion.Slerp(rotInicial, pontoDaCadeira.rotation, v);
            yield return null;
        }

        // Senta. O Animator volta sozinho para o estado sentado quando a animação acaba.
        TocarEstado(estadoSentando, 0.2f);
        Terminou = true;
    }

    private void PosicionarNa(Transform ponto)
    {
        transform.SetPositionAndRotation(ponto.position, ponto.rotation);
    }

    private void TocarEstado(string estado, float transicao)
    {
        if (animator == null || string.IsNullOrEmpty(estado)) return;
        int hash = Animator.StringToHash(estado);
        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning($"[EntradaPersonagem] {name}: o Animator não tem o estado '{estado}'.");
            return;
        }
        animator.CrossFadeInFixedTime(hash, transicao);
    }

    private static void SetVisivel(Renderer[] renderers, bool visivel)
    {
        foreach (var r in renderers) r.enabled = visivel;
    }
}
