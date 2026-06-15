using UnityEngine;
using UnityEngine.SceneManagement;
using OutRunGame.GameLoop;

namespace OutRunGame.UI
{
    /// <summary>
    /// HUD de corrida (IMGUI, zero setup de Canvas) para a Etapa 3:
    ///   • Tempo restante (grande, vermelho quando baixo).
    ///   • Posição (1º/2º) vs rival e contagem de checkpoints.
    ///   • Contagem inicial 3..2..1..GO e telas de VITÓRIA / DERROTA / TEMPO ESGOTADO.
    ///   • R reinicia a cena.
    /// </summary>
    public class RaceHUD : MonoBehaviour
    {
        public RaceManager race;
        public LapTimer    timer;

        GUIStyle _big, _mid, _banner, _button;

        void Update()
        {
            // Reinício rápido por teclado (desktop). No mobile, use o botão da tela final.
            if (UnityEngine.Input.GetKeyDown(KeyCode.R))
                Restart();
        }

        void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        void EnsureStyles()
        {
            if (_big != null) return;
            _big    = new GUIStyle { fontSize = 64, fontStyle = FontStyle.Bold,
                                     alignment = TextAnchor.UpperCenter };
            _mid    = new GUIStyle { fontSize = 28, fontStyle = FontStyle.Bold };
            _banner = new GUIStyle { fontSize = 72, fontStyle = FontStyle.Bold,
                                     alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 38, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            if (race == null) return;
            EnsureStyles();

            float w = Screen.width;

            // ── Tempo (topo, centro) ──
            if (timer != null)
            {
                bool low = timer.TimeRemaining <= 5f;
                _big.normal.textColor = low ? new Color(1f, 0.25f, 0.2f) : Color.white;
                Shadowed(new Rect(0, 12, w, 80), $"{timer.TimeRemaining:0.0}", _big);
            }

            // ── Posição + checkpoints (canto superior esquerdo) ──
            _mid.normal.textColor = Color.white;
            _mid.alignment = TextAnchor.UpperLeft;
            string posTxt = race.PlayerPosition == 1 ? "1º" : "2º";
            Shadowed(new Rect(20, 20, 400, 120),
                $"Posição: {posTxt}\nCheckpoints: {race.CheckpointsPassed}/{race.TotalCheckpoints}", _mid);

            // ── Contagem inicial ──
            if (race.Current == RaceManager.State.Countdown)
            {
                int n = Mathf.CeilToInt(race.CountdownRemaining);
                _banner.normal.textColor = Color.white;
                Shadowed(new Rect(0, 0, w, Screen.height), n > 0 ? n.ToString() : "GO!", _banner);
            }

            // ── Telas de fim ──
            if (race.Current == RaceManager.State.Finished ||
                race.Current == RaceManager.State.GameOver)
            {
                string msg; Color col;
                if (race.Current == RaceManager.State.GameOver)
                { msg = "TEMPO ESGOTADO"; col = new Color(1f, 0.3f, 0.2f); }
                else if (race.Outcome == RaceManager.Result.Won)
                { msg = "VOCÊ VENCEU!"; col = new Color(0.4f, 1f, 0.5f); }
                else
                { msg = "O RIVAL VENCEU"; col = new Color(1f, 0.6f, 0.2f); }

                float h = Screen.height;

                // Painel escuro semitransparente cobrindo a tela (foco na decisão).
                Color prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                GUI.color = prev;

                _banner.normal.textColor = col;
                Shadowed(new Rect(0, h * 0.22f, w, 100), msg, _banner);

                // Botão de reiniciar — funciona com toque no mobile e clique no desktop.
                float bw = Mathf.Min(420f, w * 0.6f);
                float bh = Mathf.Max(96f, h * 0.16f);
                var btnRect = new Rect((w - bw) * 0.5f, h * 0.52f, bw, bh);
                if (GUI.Button(btnRect, "REINICIAR", _button))
                    Restart();
            }
        }

        // Desenha o texto com sombra preta para legibilidade sobre qualquer fundo.
        void Shadowed(Rect r, string text, GUIStyle style)
        {
            Color c = style.normal.textColor;
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }
    }
}
