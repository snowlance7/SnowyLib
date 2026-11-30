using Dawn;
using Dawn.Utils;
using Dissonance;
using GameNetcodeStuff;
using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.SceneManagement;
using static SnowyLib.Plugin;

namespace SnowyLib
{
    public static class PlayerControllerBExtensions
    {
        public static StatusEffectController StatusEffectController(this PlayerControllerB player)
        {
            return player.gameObject.TryGetComponent(out StatusEffectController controller) ? controller : player.gameObject.AddComponent<StatusEffectController>();
        }

        /// <summary>
        /// Attempts to grab the specified grabbable object if the player meets all requirements.
        /// </summary>
        /// <param name="player">The player attempting to grab the object.</param>
        /// <param name="grabbableObject">The object to be grabbed.</param>
        /// <returns>true if the object was successfully grabbed; otherwise, false.</returns>
        public static bool GrabGrabbableObject(this PlayerControllerB player, GrabbableObject grabbableObject)
        {
            if (player != localPlayer)
            {
                NetworkHandler.Instance.GrabGrabbableObjectRpc(player.actualClientId, grabbableObject.NetworkObject);
                return true;
            }

            if (player.twoHanded || player.sinkingValue > 0.73f) { return false; }

            player.currentlyGrabbingObject = grabbableObject;

            if (!GameNetworkManager.Instance.gameHasStarted && !player.currentlyGrabbingObject.itemProperties.canBeGrabbedBeforeGameStart && StartOfRound.Instance.testRoom == null) { return false; }

            player.grabInvalidated = false;

            if (player.currentlyGrabbingObject == null || player.inSpecialInteractAnimation || player.currentlyGrabbingObject.isHeld || player.currentlyGrabbingObject.isPocketed) { return false; }

            NetworkObject networkObject = player.currentlyGrabbingObject.NetworkObject;
            if (networkObject == null || !networkObject.IsSpawned) { return false; }

            player.currentlyGrabbingObject.InteractItem();

            if (!player.currentlyGrabbingObject.grabbable || player.FirstEmptyItemSlot(player.currentlyGrabbingObject) == -1) { return false; }

            player.playerBodyAnimator.SetBool("GrabInvalidated", value: false);
            player.playerBodyAnimator.SetBool("GrabValidated", value: false);
            player.playerBodyAnimator.SetBool("cancelHolding", value: false);
            player.playerBodyAnimator.ResetTrigger("Throw");
            player.SetSpecialGrabAnimationBool(setTrue: true);
            player.isGrabbingObjectAnimation = true;
            player.cursorIcon.enabled = false;
            player.cursorTip.text = "";
            player.twoHanded = player.currentlyGrabbingObject.itemProperties.twoHanded;
            player.carryWeight = Mathf.Clamp(player.carryWeight + (player.currentlyGrabbingObject.itemProperties.weight - 1f), 1f, 10f);
            StartOfRound.Instance.SendChangedWeightEvent();
            if (player.currentlyGrabbingObject.itemProperties.grabAnimationTime > 0f)
            {
                player.grabObjectAnimationTime = player.currentlyGrabbingObject.itemProperties.grabAnimationTime;
            }
            else
            {
                player.grabObjectAnimationTime = 0.4f;
            }
            if (!player.isTestingPlayer)
            {
                player.GrabObjectServerRpc(networkObject);
            }
            if (player.grabObjectCoroutine != null)
            {
                player.StopCoroutine(player.grabObjectCoroutine);
            }
            player.grabObjectCoroutine = player.StartCoroutine(player.GrabObject());

            return true;
        }

        /// <summary>
        /// Enables or disables player interaction, look input, and movement.
        /// </summary>
        /// <param name="player">The player controller to modify.</param>
        /// <param name="value">true to freeze the player; false to unfreeze.</param>
        public static void FreezePlayer(this PlayerControllerB player, bool value)
        {
            Utils.localPlayerFrozen = value;
            player.disableInteract = value;
            player.disableLookInput = value;
            player.disableMoveInput = value;
        }

        /// <summary>
        /// Sets the visibility of the player's scavenger model and related components.
        /// </summary>
        /// <param name="player">The player controller whose scavenger model visibility is being changed.</param>
        /// <param name="value">true to make the scavenger model invisible; false to make it visible.</param>
        public static void MakePlayerInvisible(this PlayerControllerB player, bool value)
        {
            GameObject scavengerModel = player.gameObject.transform.Find("ScavengerModel").gameObject;
            if (scavengerModel == null) { logger.LogError("ScavengerModel not found"); return; }
            scavengerModel.transform.Find("LOD1").gameObject.SetActive(!value);
            scavengerModel.transform.Find("LOD2").gameObject.SetActive(!value);
            scavengerModel.transform.Find("LOD3").gameObject.SetActive(!value);
            scavengerModel.transform.Find("metarig/spine/spine.001/spine.002/spine.003/LevelSticker").gameObject.SetActive(!value);
            scavengerModel.transform.Find("metarig/spine/spine.001/spine.002/spine.003/BetaBadge").gameObject.SetActive(!value);
            player.playerBadgeMesh.gameObject.SetActive(!value);

        }

        /// <summary>
        /// Rebuilds the animation rig for the specified player controller.
        /// </summary>
        /// <param name="player">The player controller whose animation rig is rebuilt.</param>
        public static void RebuildRig(this PlayerControllerB player)
        {
            if (player != null && player.playerBodyAnimator != null)
            {
                player.playerBodyAnimator.WriteDefaultValues();
                player.playerBodyAnimator.GetComponent<RigBuilder>()?.Build();
            }
        }

        /// <summary>
        /// Applies or removes a muffling effect to the player's voice chat audio.
        /// </summary>
        /// <param name="player">The player controller to modify.</param>
        /// <param name="muffle">true to enable the muffling effect; false to disable it.</param>
        public static void MufflePlayer(this PlayerControllerB player, bool muffle)
        {
            if (player.currentVoiceChatAudioSource == null)
            {
                StartOfRound.Instance.RefreshPlayerVoicePlaybackObjects();
            }
            if (player.currentVoiceChatAudioSource != null)
            {
                player.currentVoiceChatAudioSource.GetComponent<AudioLowPassFilter>().lowpassResonanceQ = muffle ? 5f : 1f;
                OccludeAudio component = player.currentVoiceChatAudioSource.GetComponent<OccludeAudio>();
                component.overridingLowPass = muffle;
                component.lowPassOverride = muffle ? 500f : 20000f;
                player.voiceMuffledByEnemy = muffle;
            }
        }

        public static bool IsPlayerSpeaking(this PlayerControllerB player, float amplitudeThreshold = 0.005f, bool useRelativeAmplitude = true)
        {
            VoicePlayerState? voicePlayerState = player.GetVoicePlayerState();
            if (voicePlayerState == null) { return false; }
            return voicePlayerState.IsSpeaking && GetPlayerVoiceAmplitude(player, useRelativeAmplitude) > amplitudeThreshold;
        }

        public static bool IsPlayerMuted(this PlayerControllerB player)
        {
            VoicePlayerState? voicePlayerState = player.GetVoicePlayerState();
            return voicePlayerState == null || !voicePlayerState.IsConnected;
        }

        public static float GetPlayerVoiceAmplitude(this PlayerControllerB player, bool getRelativeAmplitude = false)
        {
            VoicePlayerState? voicePlayerState = player.GetVoicePlayerState();
            if (voicePlayerState == null || !voicePlayerState.IsConnected) { return 0f; }
            return getRelativeAmplitude ? voicePlayerState.Amplitude / Mathf.Clamp(StartOfRound.Instance.averageVoiceAmplitude, 0.008f, 0.5f) : voicePlayerState.Amplitude;
        }

        public static VoicePlayerState? GetVoicePlayerState(this PlayerControllerB player)
        {
            VoicePlayerState? voicePlayerState = player.voicePlayerState;
            if (player.IsLocalPlayer() && !string.IsNullOrEmpty(StartOfRound.Instance.voiceChatModule.LocalPlayerName))
                voicePlayerState = StartOfRound.Instance.voiceChatModule.FindPlayer(StartOfRound.Instance.voiceChatModule.LocalPlayerName);
            if (voicePlayerState == null)
                StartOfRound.Instance.RefreshPlayerVoicePlaybackObjects();
            voicePlayerState ??= player.voicePlayerState;
            return voicePlayerState;
        }

        [System.Obsolete("Use DiscardItemInSlotSynced instead", true)]
        public static void DiscardItemInSlotAndSync(this PlayerControllerB player, int slot, bool placeObject = false, NetworkObject? parentObjectTo = null, Vector3 placePosition = default(Vector3), bool matchRotationOfParent = true, bool setInShip = false, bool setInElevator = false, Vector3 syncedPlayerPosition = default(Vector3), Vector3 syncedHeldObjectPosition = default(Vector3), Vector3 syncedHeldObjectRotation = default(Vector3), Vector3 syncedPlayerCamPosition = default(Vector3), Vector3 syncedPlayerCamRotation = default(Vector3))
        {
            player.DiscardItemInSlotSynced(slot, placeObject, parentObjectTo, placePosition, matchRotationOfParent, setInShip, setInElevator, syncedPlayerPosition, syncedHeldObjectPosition, syncedHeldObjectRotation, syncedPlayerCamPosition, syncedPlayerCamRotation);
        }

        public static void DiscardItemInSlotSynced(this PlayerControllerB player, int slot, bool placeObject = false, NetworkObject? parentObjectTo = null, Vector3 placePosition = default(Vector3), bool matchRotationOfParent = true, bool setInShip = false, bool setInElevator = false, Vector3 syncedPlayerPosition = default(Vector3), Vector3 syncedHeldObjectPosition = default(Vector3), Vector3 syncedHeldObjectRotation = default(Vector3), Vector3 syncedPlayerCamPosition = default(Vector3), Vector3 syncedPlayerCamRotation = default(Vector3))
        {
            if (parentObjectTo != null)
            {
                NetworkHandler.Instance.DiscardItemInSlotRpc(player.actualClientId, slot, parentObjectTo, placeObject, placePosition, matchRotationOfParent, setInShip, setInElevator, syncedPlayerPosition, syncedHeldObjectPosition, syncedHeldObjectRotation, syncedPlayerCamPosition, syncedPlayerCamRotation);
            }
            else
            {
                NetworkHandler.Instance.DiscardItemInSlotRpc(player.actualClientId, slot, placeObject, placePosition, matchRotationOfParent, setInShip, setInElevator, syncedPlayerPosition, syncedHeldObjectPosition, syncedHeldObjectRotation, syncedPlayerCamPosition, syncedPlayerCamRotation);
            }
        }

        public static void DiscardItemInSlot(this PlayerControllerB player, int slot, bool placeObject = false, NetworkObject? parentObjectTo = null, Vector3 placePosition = default(Vector3), bool matchRotationOfParent = true, bool setInShip = false, bool setInElevator = false, Vector3 syncedPlayerPosition = default(Vector3), Vector3 syncedHeldObjectPosition = default(Vector3), Vector3 syncedHeldObjectRotation = default(Vector3), Vector3 syncedPlayerCamPosition = default(Vector3), Vector3 syncedPlayerCamRotation = default(Vector3))
        {
            if (player.currentItemSlot == slot)
            {
                player.DiscardHeldObject(placeObject: placeObject, parentObjectTo: parentObjectTo, placePosition: placePosition, matchRotationOfParent: matchRotationOfParent);
                return;
            }
            GrabbableObject? item = player.ItemSlots[slot];
            if (item == null) { return; }
            player.DropHeldItem(item, itemsFall: true, disconnecting: false, syncedPlayerPosition, syncedHeldObjectPosition, syncedHeldObjectRotation, syncedPlayerCamPosition, syncedPlayerCamRotation, setInShip, setInElevator);
            if (player.IsOwner)
            {
                HUDManager.Instance.itemSlotIcons[slot].enabled = false;
                player.ItemSlots[slot] = null;
            }
        }

        public static bool IsPlayerWithinShipBounds(this PlayerControllerB player)
        {
            int sceneCount = SceneManager.sceneCount;
            Scene[] array = new Scene[sceneCount];
            int num = 0;
            for (int i = 0; i < sceneCount; i++)
            {
                array[i] = SceneManager.GetSceneAt(i);
                if (array[i].name == "CompanyBuilding")
                {
                    num++;
                }
            }
            if (num == 1)
            {
                return true;
            }
            if (GameNetworkManager.Instance.localPlayerController.isPlayerDead)
            {
                return false;
            }
            return StartOfRound.Instance.shipBounds.bounds.Contains(player.transform.position);
        }

        [System.Obsolete("Use SpawnAndGrabGrabbableObjectSynced instead", true)]
        public static void SpawnAndGrabItem(this PlayerControllerB player, NamespacedKey<DawnItemInfo> key)
        {
            SpawnAndGrabGrabbableObjectSynced(player, key);
        }

        public static void SpawnAndGrabGrabbableObject(this PlayerControllerB player, NamespacedKey<DawnItemInfo> key, Action<GrabbableObject> actionAfterSpawn)
        {
            if (!IsServerOrHost) { logger.LogError("SpawnAndGrabGrabbableObject: This method can only be used by the server"); return; }
            Utils.SpawnItem(key, player.transform.position, actionAfterSpawn: (item) =>
            {
                actionAfterSpawn.Invoke(item);
                player.GrabGrabbableObject(item);
            });
        }

        public static void SpawnAndGrabGrabbableObjectSynced(this PlayerControllerB player, NamespacedKey<DawnItemInfo> key)
        {
            NetworkHandler.Instance.SpawnAndGrabItemRpc(player.actualClientId, key);
        }

        public static void HealPlayer(this PlayerControllerB player, int healAmount, bool allowOverhealing = false)
        {
            player.health = allowOverhealing ? player.health + healAmount : Mathf.Clamp(player.health + healAmount, 0, 100);

            if (localPlayer == player)
            {
                HUDManager.Instance.UpdateHealthUI(player.health, hurtPlayer: false);
            }
        }

        [System.Obsolete("Use HealPlayerSynced instead", true)]
        public static void HealPlayerAndSync(this PlayerControllerB player, int healAmount, bool allowOverhealing = false)
        {
            player.HealPlayerSynced(healAmount, allowOverhealing);
        }

        public static void HealPlayerSynced(this PlayerControllerB player, int healAmount, bool allowOverhealing = false)
        {
            NetworkHandler.Instance.HealPlayerRpc(player.actualClientId, healAmount, allowOverhealing);
        }

        public static int GetCurrentEmote(this PlayerControllerB player)
        {
            if (!player.performingEmote) { return 0; }
            return player.playerBodyAnimator.GetInteger("emoteNumber");
        }

        public static void AddForce(this PlayerControllerB player, Vector3 direction, float force)
        {
            player.playerRigidbody.isKinematic = false;
            player.playerRigidbody.velocity = Vector3.zero;
            player.externalForceAutoFade += direction * force;
            player.playerRigidbody.isKinematic = true;
        }

        public static void ChangePlayerSize(this PlayerControllerB player, float size, bool hideScavengerHelmet = false)
        {
            player.thisPlayerBody.localScale = new Vector3(size, size, size);
            player.RebuildRig();

            if (hideScavengerHelmet && localPlayer == player)
            {
                if (size < 1f && localPlayer.localVisor.gameObject.activeSelf)
                {
                    localPlayer.localVisor.gameObject.SetActive(false);
                }
                else if (size >= 1f && !localPlayer.localVisor.gameObject.activeSelf)
                {
                    localPlayer.localVisor.gameObject.SetActive(true);
                }
            }

            loggerE?.LogDebug($"Changed player size to {player.thisPlayerBody.localScale}");
        }

        [System.Obsolete("Use ChangePlayerSizeSynced instead", true)]
        public static void ChangePlayerSizeAndSync(this PlayerControllerB player, float size, bool hideScavengerHelmet = false)
        {
            player.ChangePlayerSizeSynced(size, hideScavengerHelmet);
        }

        public static void ChangePlayerSizeSynced(this PlayerControllerB player, float size, bool hideScavengerHelmet = false)
        {
            NetworkHandler.Instance.ChangePlayerSizeRpc(player.actualClientId, size, hideScavengerHelmet);
        }

        public static void TeleportPlayerSynced(this PlayerControllerB player, Vector3 pos, bool withRotation = false, float rot = 0f, bool allowInteractTrigger = false, bool enableController = true)
        {
            NetworkHandler.Instance.TeleportPlayerRpc(player.actualClientId, pos, withRotation, rot, allowInteractTrigger, enableController);
        }

        public static void TeleportPlayerSynced(this PlayerControllerB player, Vector3 pos, bool isInsideFactory, bool withRotation = false, float rot = 0f, bool allowInteractTrigger = false, bool enableController = true)
        {
            NetworkHandler.Instance.TeleportPlayerRpc(player.actualClientId, pos, isInsideFactory, withRotation, rot, allowInteractTrigger, enableController);
        }

        public static void DespawnHeldObject(this PlayerControllerB player, float delay)
        {
            Utils.InvokeAfterDelay(() => player.DespawnHeldObject(), delay);
        }

        public static void DespawnHeldObjectSynced(this PlayerControllerB player)
        {
            NetworkHandler.Instance.DespawnHeldObjectRpc(player.actualClientId);
        }

        public static bool PlayerIsTargetable(this PlayerControllerB player)
        {
            return player.isPlayerControlled && !player.isPlayerDead && player.inAnimationWithEnemy == null && player.sinkingValue < 0.73f;
        }
    }
}
