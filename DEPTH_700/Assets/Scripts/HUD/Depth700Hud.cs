using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
public sealed class Depth700Hud : MonoBehaviour
{

    [SerializeField, Min(.1f)] private float interactionDistance = 3f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    [SerializeField] private RectTransform content;
    [SerializeField] private Text[] objectives, names, roles, slotLabels;
    [SerializeField] private GameObject[] playerRows;
    [SerializeField] private Image[] slots;
    [SerializeField] private Text healthText, promptText, statusText;
    [SerializeField] private Image healthFill;
    [SerializeField] private RectTransform prompt, holdHeader;
    [SerializeField] private HudReticleGraphic reticle;

    private NetworkObject localPlayer;
    private PlayerInventory inventory;
    private PlayerInteraction interaction;
    private PlayerFloodDeath death;
    private Camera view;
    private WorldPickup heldItem;
    private FailureObject[] failures;
    private float refreshAt, heldTime;
    private Object lastTarget;
    private readonly List<string> statuses = new();
    private static readonly Color Ink = new(.035f,.09f,.11f,.88f);
    private static readonly Color White = new(.87f,.93f,.94f,1f);
    private static readonly Color Muted = new(.55f,.69f,.72f,1f);
    private static readonly Color Accent = new(1f,.68f,.32f,1f);
    private static readonly Color Line = new(.42f,.57f,.57f,.8f);
    private static readonly Color DarkSlot = new(.04f,.10f,.12f,.82f);

    // Optional entry point for future local status effects.
    public void SetStatus(string status, bool active)
    {
        if (string.IsNullOrWhiteSpace(status)) return;
        if (active && !statuses.Contains(status)) statuses.Add(status);
        if (!active) statuses.Remove(status);
    }

    private void Update()
    {
        var manager = NetworkManager.Singleton;
        NetworkObject player = manager != null && manager.IsClient && manager.SpawnManager != null
            ? manager.SpawnManager.GetLocalPlayerObject() : null;
        if (player != localPlayer)
        {
            localPlayer = player;
            inventory = player != null ? player.GetComponent<PlayerInventory>() : null;
            interaction = player != null ? player.GetComponent<PlayerInteraction>() : null;
            death = player != null ? player.GetComponent<PlayerFloodDeath>() : null;
            refreshAt = 0;
            statuses.Clear();
        }
        bool visible = player != null && player.IsSpawned && !RepairViewController.IsOpen;
        if (content.gameObject.activeSelf != visible) content.gameObject.SetActive(visible);
        if (!visible) { heldTime = 0; lastTarget = null; return; }
        if (view == null || !view.isActiveAndEnabled) view = Camera.main;
        if (Time.unscaledTime >= refreshAt)
        {
            refreshAt = Time.unscaledTime + .5f;
            failures = FindObjectsByType<FailureObject>(FindObjectsSortMode.None);
            heldItem = FindHeld(player);
            RefreshObjectives();
            RefreshPlayers(manager);
        }
        bool dead = death != null && death.IsDead;
        float health = dead ? 0f : 1f;
        healthFill.rectTransform.sizeDelta = new Vector2(240f * health, 5f);
        healthText.text = dead ? "0%" : "100%";
        statusText.text = dead ? "DECEASED" : string.Join("  /  ", statuses);
        statusText.gameObject.SetActive(dead || statuses.Count > 0);
        RefreshSlots();
        RefreshPrompt(dead);
    }

    private void RefreshObjectives()
    {
        int n = 0;
        if (failures != null)
            foreach (var f in failures)
            {
                if (f == null || !f.IsSpawned || !f.IsBroken || n >= objectives.Length) continue;
                objectives[n].text = (n+1).ToString("00") + "   " + FailureTitle(f);
                objectives[n].gameObject.SetActive(true);
                n++;
            }
        for (; n < objectives.Length; n++) objectives[n].gameObject.SetActive(false);
    }

    private static string FailureTitle(FailureObject f)
    {
        if (f is FuseBoxFailure) return "REPLACE BLOWN FUSE";
        if (f is PipeBreachFailure) return "REPAIR BROKEN PIPE";
        if (f is PumpFailure) return "REPAIR WATER PUMP";
        if (f is CoolingFailure) return "CALIBRATE REACTOR COOLING";
        if (f is PressureValveFailure) return "ADJUST PIPE PRESSURE";
        return f.InteractionName.ToUpperInvariant();
    }

    private void RefreshPlayers(NetworkManager manager)
    {
        int n = 0;
        if (manager != null && manager.SpawnManager != null)
        {
            var players = new List<NetworkObject>();
            foreach (var obj in manager.SpawnManager.SpawnedObjectsList)
                if (obj != null && obj.IsPlayerObject) players.Add(obj);
            players.Sort((a,b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            foreach (var p in players)
            {
                if (n >= playerRows.Length) break;
                playerRows[n].SetActive(true);
                bool host = p.OwnerClientId == NetworkManager.ServerClientId;
                names[n].text = host ? "HOST" : "PLAYER " + p.OwnerClientId;
                var d = p.GetComponent<PlayerFloodDeath>();
                roles[n].text = d != null && d.IsDead ? "DEAD" : (host ? "HOST" : "CREW");
                n++;
            }
        }
        for (; n < playerRows.Length; n++) playerRows[n].SetActive(false);
    }

    private static WorldPickup FindHeld(NetworkObject player)
    {
        foreach (var item in player.GetComponentsInChildren<WorldPickup>(true))
            if (item.IsSpawned && item.IsHeld) return item;
        return null;
    }

    private void RefreshSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            string item = i == 4 ? (heldItem != null ? heldItem.ItemId : "") :
                (inventory != null && i < inventory.Slots.Count ? inventory.Slots[i].ToString() : "");
            slotLabels[i].text = string.IsNullOrEmpty(item) ? "·" :
                (item.Length > 6 ? item.Substring(0, 6) : item).ToUpperInvariant();
            slots[i].color = string.IsNullOrEmpty(item) ? DarkSlot : new Color(.17f,.23f,.23f,.95f);
        }
    }

    private void RefreshPrompt(bool dead)
    {
        Object target = null;
        IInteractable interactable = null;
        if (!dead && view != null)
        {
            Ray ray = new(view.transform.position, view.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactionLayers))
            {
                interactable = hit.collider.GetComponentInParent<IInteractable>();
                target = interactable as Object;
                if (target is FailureObject failure && !failure.IsBroken)
                {
                    target = null;
                    interactable = null;
                }
            }
        }

        PipeBreachFailure pipe = target as PipeBreachFailure;
        bool canHold = pipe != null && pipe.IsBroken;
        bool holding = canHold && interaction != null && Input.GetKey(interaction.InteractKey) &&
            inventory != null && inventory.TryGetHeldItem(PipeBreachFailure.WelderItemId, out _);
        if (target != lastTarget || !holding) heldTime = 0f;
        if (holding) heldTime += Time.deltaTime;
        lastTarget = target;

        reticle.SetHold(canHold, canHold ? heldTime / Mathf.Max(.1f, pipe.WeldingDuration) : 0f);
        holdHeader.gameObject.SetActive(canHold);
        prompt.gameObject.SetActive(interactable != null && target != null);
        if (interactable != null && target != null)
        {
            promptText.text = canHold ? "HOLD · REPAIR PIPE"
                : "INTERACT · " + interactable.InteractionName.ToUpperInvariant();
        }
    }

}

