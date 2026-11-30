using GameNetcodeStuff;
using System.Collections.Generic;
using UnityEngine;

namespace SnowyLib;

public static class TransformExtensions
{
    public static PlayerControllerB? CheckLineOfSightForPlayer(this Transform eye, float width = 45f, int range = 60, int proximityAwareness = -1, bool canSeeThroughFog = true)
    {
        if (eye.position.IsOutside() && !canSeeThroughFog && TimeOfDay.Instance.currentLevelWeather == LevelWeatherType.Foggy)
        {
            range = Mathf.Clamp(range, 0, 30);
        }
        float num = 1000f;
        for (int i = 0; i < StartOfRound.Instance.allPlayerScripts.Length; i++)
        {
            Vector3 position = StartOfRound.Instance.allPlayerScripts[i].gameplayCamera.transform.position;
            num = Vector3.Distance(position, eye.position);
            Vector3 to = position - eye.position;
            if (num < (float)range && (Vector3.Angle(eye.forward, to) < width || (proximityAwareness != -1 && num < (float)proximityAwareness)) && !Physics.Linecast(eye.position, position, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore) && !Physics.Linecast(position, eye.position, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore))
            {
                return StartOfRound.Instance.allPlayerScripts[i];
            }
        }
        return null;
    }

    public static float LineOfSightToPositionAngle(this Transform eye, Vector3 position, int range = 60, float proximityAwareness = -1f, int layerMask = -1)
    {
        if (layerMask == -1)
        {
            layerMask = StartOfRound.Instance.collidersRoomDefaultAndFoliage;
        }
        if (Vector3.Distance(eye.position, position) < (float)range && !Physics.Linecast(eye.position, position, layerMask, QueryTriggerInteraction.Ignore))
        {
            Debug.DrawLine(eye.forward, position - eye.position, Color.yellow, 0.6f);
            return Vector3.Angle(eye.forward, position - eye.position);
        }
        return -361f;
    }

    public static PlayerControllerB[]? GetAllPlayersInLineOfSight(this Transform eye, float width = 45f, int range = 60, float proximityCheck = -1f, int layerMask = -1, bool canSeeThroughFog = true)
    {
        bool isOutside = eye.position.IsOutside();

        if (layerMask == -1)
        {
            layerMask = StartOfRound.Instance.collidersAndRoomMaskAndDefault;
        }
        if (isOutside && !canSeeThroughFog && TimeOfDay.Instance.currentLevelWeather == LevelWeatherType.Foggy)
        {
            range = Mathf.Clamp(range, 0, 30);
        }
        List<PlayerControllerB> list = new List<PlayerControllerB>(4);
        for (int i = 0; i < StartOfRound.Instance.allPlayerScripts.Length; i++)
        {
            if (!StartOfRound.Instance.allPlayerScripts[i].PlayerIsTargetable())
            {
                continue;
            }
            Vector3 position = StartOfRound.Instance.allPlayerScripts[i].gameplayCamera.transform.position;
            if (Vector3.Distance(eye.position, position) < (float)range)
            {
                Vector3 to = position - eye.position;
                if ((Vector3.Angle(eye.forward, to) < width || (proximityCheck != -1f && Vector3.Distance(eye.position, StartOfRound.Instance.allPlayerScripts[i].transform.position) < proximityCheck)) && !Physics.Linecast(eye.position, position, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore) && !Physics.Linecast(position, eye.position, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore))
                {
                    list.Add(StartOfRound.Instance.allPlayerScripts[i]);
                }
            }
        }
        if (list.Count == 4)
        {
            return StartOfRound.Instance.allPlayerScripts;
        }
        if (list.Count > 0)
        {
            return list.ToArray();
        }
        return null;
    }

    public static bool CheckLineOfSightForPosition(this Transform eye, Vector3 position, float width = 45f, int range = 60, float proximityAwareness = -1f)
    {
        if (!eye.position.IsOutside())
        {
            if (position.y > -80f)
            {
                return false;
            }
        }
        else if (position.y < -100f)
        {
            return false;
        }
        if (Vector3.Distance(eye.position, position) < (float)range)
        {
            Vector3 to = position - eye.position;
            if ((Vector3.Angle(eye.forward, to) < width || (proximityAwareness != -1f && Vector3.Distance(eye.position, position) < proximityAwareness)) && !Physics.Linecast(eye.position, position, out var hitInfo, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore) && !Physics.Linecast(position, eye.position, out hitInfo, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore))
            {
                return true;
            }
        }
        return false;
    }

    public static PlayerControllerB? CheckLineOfSightForClosestPlayer(this Transform eye, float width = 45f, int range = 60, int proximityAwareness = -1, bool canSeeThroughFog = true)
    {
        if (eye.position.IsOutside() && !canSeeThroughFog && TimeOfDay.Instance.currentLevelWeather == LevelWeatherType.Foggy)
        {
            range = Mathf.Clamp(range, 0, 30);
        }
        float num = 1000f;
        float num2 = 1000f;
        int num3 = -1;
        for (int i = 0; i < StartOfRound.Instance.allPlayerScripts.Length; i++)
        {
            num = 1000f;
            Vector3 position = StartOfRound.Instance.allPlayerScripts[i].gameplayCamera.transform.position;
            Vector3 to = position - eye.position;
            bool flag = false;
            if (Vector3.Angle(eye.forward, to) < width)
            {
                flag = true;
            }
            else
            {
                num = Vector3.Distance(eye.position, position);
                if (proximityAwareness != -1 && num < (float)proximityAwareness)
                {
                    flag = true;
                }
            }
            if (!flag)
            {
                continue;
            }
            if (!Physics.Linecast(eye.position, position, out RaycastHit raycastHit, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore) && !Physics.Linecast(position, eye.position, out raycastHit, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore))
            {
                if (num == 1000f)
                {
                    num = Vector3.Distance(eye.position, position);
                }
                if (num < num2)
                {
                    num2 = num;
                    num3 = i;
                }
            }
        }
        if (num3 < 0)
        {
            return null;
        }
        return StartOfRound.Instance.allPlayerScripts[num3];
    }
}