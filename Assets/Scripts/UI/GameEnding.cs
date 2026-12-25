using System.Collections;
using Obrissom.Audio;
using Obrissom.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Obrissom.UI
{
    /// <summary>
    /// End of the game. When the Mantis falls it shows the ending panel
    /// letting each player leave the world or keep playing. Runs locally on every player.
    /// </summary>
    public class GameEnding : MonoBehaviour
    {
        [Tooltip("Seconds after the boss dies, so the victory banner is seen first.")]
        [SerializeField] private float _startDelay = 4f;

        [Header("Panel")]
        [SerializeField] private TMP_FontAsset _font;
        [Tooltip("Same frame and button as the in-game menus (exit game modal).")]
        [SerializeField] private Sprite _frameSprite;
        [SerializeField] private Sprite _buttonSprite;
        [SerializeField] private Color _textColor = new Color(0.82f, 0.82f, 0.82f);
        [SerializeField] private Color _buttonTextColor = new Color(0.89f, 0.84f, 0.58f);
        [SerializeField] private string _title = "The village is free";
        [SerializeField] private string _subtitle = "Thank you for playing";
        [SerializeField] private string _leaveText = "Leave the world";
        [SerializeField] private string _stayText = "Keep playing";
        [SerializeField] private string _hostWarning = "As the host, leaving ends the match for everyone";

        private bool _played;
        private GameObject _panel;
        private HudToggle _hud;
        private bool _hudWasVisible;
        private Behaviour[] _playerControls;
        private bool[] _controlsWereEnabled;

        // Called on every player when the Mantis dies (MantisBoss.ShowVictoryRpc)
        public void Play()
        {
            if (_played) return;
            _played = true;
            StartCoroutine(PlayRoutine());
        }

        private IEnumerator PlayRoutine()
        {
            yield return new WaitForSeconds(_startDelay);

            SetPlayerControl(false);
            SetHudVisible(false);
            ShowPanel();
        }

        // OPTIONS

        private void LeaveWorld()
        {
            ClosePanel();
            if (LobbyNetworking.Instance != null) _ = LobbyNetworking.Instance.LeaveLobby();
            else Debug.LogWarning("[GameEnding] No LobbyNetworking in the game, can't leave the world.");
        }

        private void KeepPlaying()
        {
            ClosePanel();
            SetPlayerControl(true);
            SetHudVisible(true);
        }

        private void ClosePanel()
        {
            if (_panel != null) Destroy(_panel);
        }

        // PLAYER

        // Turns off the same parts the skills turn off while casting, and puts back only what was on
        private void SetPlayerControl(bool enabled)
        {
            if (!enabled)
            {
                GameObject player = GetLocalPlayer();
                if (player == null) return;

                _playerControls = new Behaviour[]
                {
                    player.GetComponent<PlayerLocomotionInput>(),
                    player.GetComponent<PlayerCombatInput>(),
                    player.GetComponent<PlayerController>(),
                };
                _controlsWereEnabled = new bool[_playerControls.Length];
            }
            if (_playerControls == null) return;

            for (int i = 0; i < _playerControls.Length; i++)
            {
                if (_playerControls[i] == null) continue;
                if (!enabled) _controlsWereEnabled[i] = _playerControls[i].enabled;
                _playerControls[i].enabled = enabled && _controlsWereEnabled[i];
            }
        }

        private void SetHudVisible(bool visible)
        {
            if (!visible)
            {
                _hud = FindAnyObjectByType<HudToggle>();
                if (_hud == null) return;
                _hudWasVisible = _hud.Visible;
            }
            if (_hud != null) _hud.Visible = visible && _hudWasVisible;
        }

        private static GameObject GetLocalPlayer()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || manager.LocalClient == null || manager.LocalClient.PlayerObject == null) return null;
            return manager.LocalClient.PlayerObject.gameObject;
        }

        // PANEL (made in code, like the quest waypoint)

        private void ShowPanel()
        {
            _panel = new GameObject("Game Ending Panel", typeof(RectTransform));
            Canvas canvas = _panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = _panel.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _panel.AddComponent<GraphicRaycaster>();

            CreateFullScreen("Shade", _panel.transform, new Color(0f, 0f, 0f, 0.45f));

            // Gold frame like the in-game menus, everything goes inside it
            Image frame = CreateRect("Frame", _panel.transform, Vector2.zero, new Vector2(820f, 500f)).gameObject.AddComponent<Image>();
            frame.sprite = _frameSprite;
            if (_frameSprite == null) frame.color = new Color(0.1f, 0.08f, 0.07f, 0.95f);
            Transform content = frame.transform;

            CreateText("Title", _title, 56f, new Vector2(0f, 120f), new Vector2(700f, 80f), content);
            CreateText("Subtitle", _subtitle, 30f, new Vector2(0f, 55f), new Vector2(700f, 50f), content);
            CreateButton("Leave Button", _leaveText, new Vector2(-165f, -50f), LeaveWorld, content);
            CreateButton("Stay Button", _stayText, new Vector2(165f, -50f), KeepPlaying, content);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost)
                CreateText("Host Warning", _hostWarning, 22f, new Vector2(0f, -145f), new Vector2(700f, 40f), content);
        }

        private Image CreateFullScreen(string name, Transform parent, Color color)
        {
            Image image = CreateRect(name, parent, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var child = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private TextMeshProUGUI CreateText(string name, string text, float size, Vector2 position, Vector2 boxSize, Transform parent = null)
        {
            RectTransform rect = CreateRect(name, parent != null ? parent : _panel.transform, position, boxSize);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) label.font = _font;
            label.text = text;
            label.fontSize = size;
            label.color = _textColor;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private void CreateButton(string name, string text, Vector2 position, UnityEngine.Events.UnityAction onClick, Transform parent)
        {
            // Same size ratio as the button sprite (318x88)
            RectTransform rect = CreateRect(name, parent, position, new Vector2(300f, 83f));
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = _buttonSprite;
            if (_buttonSprite == null) background.color = new Color(0.12f, 0.1f, 0.08f, 0.9f);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(onClick);
            rect.gameObject.AddComponent<UIButtonSound>();

            TextMeshProUGUI label = CreateText("Label", text, 30f, Vector2.zero, rect.sizeDelta, rect);
            label.color = _buttonTextColor;
        }
    }
}
