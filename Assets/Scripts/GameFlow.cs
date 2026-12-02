using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Coloque na cena de jogo. Vitória quando todos os inimigos morrerem,
/// derrota quando o player for destruído (Health destrói o objeto ao zerar a vida).
/// </summary>
public class GameFlow : MonoBehaviour
{
    public string winScene = "Vitoria_IA";
    public string loseScene = "Derrota_IA";
    [Tooltip("Espera antes de trocar de cena (segundos).")]
    public float delay = 1.5f;

    PlayerMovement _player;
    bool _hadEnemies, _ending;

    void Start()
    {
        _player = FindObjectOfType<PlayerMovement>();
        _hadEnemies = FindObjectsOfType<Enemy>().Length > 0;
    }

    void Update()
    {
        if (_ending) return;

        if (_player == null)
            End(loseScene);
        else if (_hadEnemies && FindObjectsOfType<Enemy>().Length == 0)
            End(winScene);
    }

    void End(string scene)
    {
        _ending = true;
        LastGameScene = SceneManager.GetActiveScene().name;
        Invoke(nameof(Load), delay);
        _target = scene;
    }

    string _target;
    void Load() => SceneManager.LoadScene(_target);

    /// <summary>Última fase jogada — usada pelo botão "Jogar de novo".</summary>
    public static string LastGameScene;
}
