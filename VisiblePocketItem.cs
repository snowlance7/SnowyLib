using UnityEngine;

namespace SnowyLib;

public abstract class VisiblePocketItem : PhysicsProp
{
    public abstract Vector3 PocketedPositionOffset { get; }
    public abstract Vector3 PocketedRotationOffset { get; }
    public abstract Vector3 PocketedScale { get; }
    public abstract Transform PocketedParentObject { get; }

    public override void LateUpdate()
    {
        if (parentObject != null)
        {
            base.transform.rotation = parentObject.rotation;
            base.transform.Rotate(isPocketed ? PocketedRotationOffset : itemProperties.rotationOffset);
            base.transform.position = parentObject.position;
            Vector3 positionOffset = isPocketed ? PocketedPositionOffset : itemProperties.positionOffset;
            positionOffset = parentObject.rotation * positionOffset;
            base.transform.position += positionOffset;
        }
        if (rotateObject)
        {
            base.transform.Rotate(new Vector3(0f, Time.deltaTime * 60f, 0f), Space.World);
        }
        if (radarIcon != null)
        {
            radarIcon.position = base.transform.position;
        }
    }

    public override void EquipItem()
    {
        if (base.IsOwner)
        {
            HUDManager.Instance.ClearControlTips();
            SetControlTipsForItem();
        }
        rotateObject = false;
        //EnableItemMeshes(enable: true);
        parentObject = playerHeldBy.localItemHolder;
        isPocketed = false;
        if (!hasBeenHeld)
        {
            hasBeenHeld = true;
            if (!isInShipRoom && !StartOfRound.Instance.inShipPhase && StartOfRound.Instance.currentLevel.spawnEnemiesAndScrap)
            {
                RoundManager.Instance.valueOfFoundScrapItems += scrapValue;
            }
        }
    }

    public override void PocketItem()
    {
        if (base.IsOwner && playerHeldBy != null)
        {
            playerHeldBy.IsInspectingItem = false;
        }
        isPocketed = true;
        //EnableItemMeshes(enable: false);
        parentObject = PocketedParentObject;
        base.gameObject.GetComponent<AudioSource>().PlayOneShot(itemProperties.pocketSFX, 1f);
    }
}