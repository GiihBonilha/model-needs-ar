using UnityEngine;

// Gira o objeto continuamente enquanto ele estiver ativo — usado no ícone de carregamento.
public class SpinnerRotator : MonoBehaviour
{
    [SerializeField] private float velocidade = 220f; // graus por segundo

    private void Update()
    {
        transform.Rotate(0f, 0f, -velocidade * Time.deltaTime);
    }
}