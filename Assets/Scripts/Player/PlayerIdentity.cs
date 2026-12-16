using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerIdentity : NetworkBehaviour
{
    public const int ColorCount = 6;

    private const string ColorMaterialName = "BikeColor";
    private const float ChatCooldownSeconds = 0.5f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Transform tagRoot;
    [SerializeField] private bool hideForOwner;
    [SerializeField] private float emissionIntensity = 2f;
    [SerializeField] private Color[] bikeColors =
    {
        new Color(1f, 0.1f, 0.1f),
        new Color(0f, 0.85f, 1f),
        new Color(0.6f, 0.2f, 1f),
        new Color(1f, 0.9f, 0.1f)
    };

    private float nextChatTime;
    private bool savedColorApplied;

    [Networked] public NetworkString<_16> Nickname { get; set; }
    [Networked] public int ColorIndex { get; set; }

    public static PlayerIdentity Local { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public Color TintColor => bikeColors.Length == 0 ? Color.white : bikeColors[ColorIndex % bikeColors.Length];

    public override void Spawned()
    {
        DisplayName = Nickname.Value;

        if (Object.HasInputAuthority)
        {
            Local = this;
        }

        ApplyColor();
        ShowName();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Local == this)
        {
            Local = null;
        }
    }

    public override void Render()
    {
        if (tagRoot != null && Camera.main != null)
        {
            tagRoot.rotation = Camera.main.transform.rotation;
        }

        ApplySavedColor();
    }

    public void SendChat(string message)
    {
        RPC_Say(message);
    }

    public void RequestColor(int index)
    {
        RPC_RequestColor(index);
    }

    public void TintRenderers(Renderer[] renderers, int index)
    {
        if (bikeColors.Length == 0)
        {
            return;
        }

        Color color = bikeColors[index % bikeColors.Length];

        foreach (Renderer meshRenderer in renderers)
        {
            Material[] shared = meshRenderer.sharedMaterials;
            Material[] instances = null;

            for (int i = 0; i < shared.Length; i++)
            {
                if (shared[i] == null || shared[i].name.StartsWith(ColorMaterialName) == false)
                {
                    continue;
                }

                if (instances == null)
                {
                    instances = meshRenderer.materials;
                }

                instances[i].SetColor(BaseColorId, color);
                instances[i].SetColor(EmissionColorId, color * emissionIntensity);
                instances[i].EnableKeyword("_EMISSION");
            }
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestColor(int index)
    {
        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.SetColor(Object.InputAuthority, index);
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_Say(NetworkString<_64> message)
    {
        string text = TextFilter.RemoveTags(message.Value).Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ').Trim();

        if (text.Length == 0 || Time.time < nextChatTime)
        {
            return;
        }

        nextChatTime = Time.time + ChatCooldownSeconds;
        RPC_Show(Nickname, text);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_Show(NetworkString<_16> sender, NetworkString<_64> message)
    {
        ChatBox.AddMessage(sender.Value, message.Value);
    }

    private void ApplySavedColor()
    {
        if (savedColorApplied || Object.HasInputAuthority == false || PlayerStats.Loaded == false)
        {
            return;
        }

        savedColorApplied = true;

        bool inLobby = SceneManager.GetActiveScene().buildIndex == NetworkManager.LobbySceneIndex;

        if (inLobby && PlayerStats.SavedColor >= 0 && PlayerStats.SavedColor != ColorIndex)
        {
            RequestColor(PlayerStats.SavedColor);
        }
    }

    private void ApplyColor()
    {
        TintRenderers(GetComponentsInChildren<Renderer>(), ColorIndex);
    }

    private void ShowName()
    {
        if (tagRoot == null && nameText != null)
        {
            tagRoot = nameText.transform;
        }

        if (nameText != null)
        {
            nameText.text = DisplayName;
        }

        if (tagRoot != null)
        {
            tagRoot.gameObject.SetActive(hideForOwner == false || Object.HasInputAuthority == false);
        }
    }
}
