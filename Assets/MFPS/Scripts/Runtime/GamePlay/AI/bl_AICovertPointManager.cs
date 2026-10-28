using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class bl_AICovertPointManager : MonoBehaviour
{
    public float MaxDistance = 50;
    public float UsageTime = 10;
    public float maxNeighbordDistance = 25;
    [LovattoToogle] public bool onlyAllowOneBotPerCover = true;
    [LovattoToogle] public bool ShowGizmos = true;

    public static List<bl_AICoverPoint> AllCovers = new();
    private readonly List<bl_AICoverPoint> radiusSearchBuffer = new();

    /// <summary>
    /// 
    /// </summary>
    private void OnDestroy()
    {
        // Since it's a static property, make sure to clean up after unload the scene.
        AllCovers.Clear();
    }

    /// <summary>
    /// 
    /// </summary>
    public static void Register(bl_AICoverPoint co)
    {
        AllCovers ??= new List<bl_AICoverPoint>();
        if (co != null && !AllCovers.Contains(co)) AllCovers.Add(co);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="target"></param>
    /// <returns></returns>
    public bl_AICoverPoint GetCloseCover(Transform target)
    {
        if (target == null) return null;
        if (AllCovers == null || AllCovers.Count <= 0)
        {
            // Debug.LogWarning("There is no Cover Points for bots in this scene, bots behave will be limited.");
            return null;
        }

        bl_AICoverPoint cover = null;
        Vector3 targetPosition = target.position;
        float maxDistance = Mathf.Max(0, MaxDistance);
        float maxDistanceSqr = maxDistance * maxDistance;
        float d = maxDistanceSqr;
        for (int i = 0; i < AllCovers.Count; i++)
        {
            bl_AICoverPoint candidate = AllCovers[i];
            if (candidate == null)
            {
                AllCovers.RemoveAt(i--);
                continue;
            }

            float dis = (targetPosition - candidate.Position).sqrMagnitude;
            if (dis < maxDistanceSqr && dis < d)
            {
                d = dis;
                cover = candidate;
            }
        }
        cover = CheckCoverUsage(cover);
        return cover;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="target"></param>
    /// <param name="radius"></param>
    /// <returns></returns>
    public bl_AICoverPoint GetCoverOnRadius(Transform target, float radius)
    {
        if (target == null) return null;
        if (AllCovers == null || AllCovers.Count <= 0)
        {
            return null;
        }

        radiusSearchBuffer.Clear();
        Vector3 targetPosition = target.position;
        radius = Mathf.Max(0, radius);
        float radiusSqr = radius * radius;
        for (int i = 0; i < AllCovers.Count; i++)
        {
            bl_AICoverPoint candidate = AllCovers[i];
            if (candidate == null)
            {
                AllCovers.RemoveAt(i--);
                continue;
            }

            if ((targetPosition - candidate.Position).sqrMagnitude <= radiusSqr)
            {
                radiusSearchBuffer.Add(candidate);
            }
        }
        bl_AICoverPoint cp = null;
        if (radiusSearchBuffer.Count > 0)
        {
            cp = radiusSearchBuffer[Random.Range(0, radiusSearchBuffer.Count)];
        }
        if (cp == null && AllCovers.Count > 0) { cp = AllCovers[Random.Range(0, AllCovers.Count)]; }

        return cp;
    }

    /// <summary>
    /// Get all cover points within a specified radius from a position
    /// </summary>
    /// <param name="position">The center position to search from</param>
    /// <param name="radius">The radius to search within</param>
    /// <returns>List of all cover points within the radius</returns>
    public List<bl_AICoverPoint> GetAllCoverPointsInRadius(Vector3 position, float radius)
    {
        var coverPointsInRadius = new List<bl_AICoverPoint>();
        GetAllCoverPointsInRadius(position, radius, coverPointsInRadius);
        return coverPointsInRadius;
    }

    /// <summary>
    /// Fill a caller-owned list with all cover points inside the radius.
    /// </summary>
    public void GetAllCoverPointsInRadius(Vector3 position, float radius, List<bl_AICoverPoint> results)
    {
        if (results == null) return;
        results.Clear();

        if (AllCovers == null || AllCovers.Count <= 0)
        {
            return;
        }

        radius = Mathf.Max(0, radius);
        float radiusSqr = radius * radius;
        for (int i = 0; i < AllCovers.Count; i++)
        {
            bl_AICoverPoint candidate = AllCovers[i];
            if (candidate == null)
            {
                AllCovers.RemoveAt(i--);
                continue;
            }

            if ((position - candidate.Position).sqrMagnitude <= radiusSqr)
            {
                results.Add(candidate);
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="target"></param>
    /// <returns></returns>
    public bl_AICoverPoint GetNearestCoverForced(Transform target)
    {
        if (target == null) return null;
        if (AllCovers == null || AllCovers.Count <= 0)
        {
            return null;
        }

        bl_AICoverPoint cover = null;
        Vector3 targetPosition = target.position;
        float d = float.PositiveInfinity;
        for (int i = 0; i < AllCovers.Count; i++)
        {
            bl_AICoverPoint candidate = AllCovers[i];
            if (candidate == null)
            {
                AllCovers.RemoveAt(i--);
                continue;
            }

            float dis = (targetPosition - candidate.Position).sqrMagnitude;
            if (dis < d)
            {
                d = dis;
                cover = candidate;
            }
        }
        cover = CheckCoverUsage(cover);
        return cover;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="target"></param>
    /// <param name="overrdidePoint"></param>
    /// <returns></returns>
    public bl_AICoverPoint GetCloseCover(Transform target, bl_AICoverPoint overrdidePoint)
    {
        if (target == null || AllCovers == null || AllCovers.Count == 0) return null;

        bl_AICoverPoint cover = null;
        Vector3 targetPosition = target.position;
        float maxDistance = Mathf.Max(0, MaxDistance);
        float maxDistanceSqr = maxDistance * maxDistance;
        float d = maxDistanceSqr;
        for (int i = 0; i < AllCovers.Count; i++)
        {
            bl_AICoverPoint candidate = AllCovers[i];
            if (candidate == null)
            {
                AllCovers.RemoveAt(i--);
                continue;
            }

            float dis = (targetPosition - candidate.Position).sqrMagnitude;
            if (dis < maxDistanceSqr && dis < d && candidate != overrdidePoint)
            {
                d = dis;
                cover = candidate;
            }
        }
        cover = CheckCoverUsage(cover);
        return cover;
    }

    /// <summary>
    /// Find a cover point that is at least minDistance away from the given position
    /// </summary>
    /// <param name="fromPosition">position reference to use as the avoid position.</param>
    /// <param name="minDistance">min distance of the cover point from the fromPosition</param>
    /// <returns></returns>
    public bl_AICoverPoint GetCoverOutsideOfRadius(Vector3 fromPosition, float minDistance = 20f)
    {
        if (AllCovers == null || AllCovers.Count == 0) return null;

        minDistance = Mathf.Max(0, minDistance);
        bl_AICoverPoint nearestSafeCoverPoint = null;
        float nearestDistanceSqr = float.MaxValue;
        float minDistanceSqr = minDistance * minDistance;
        float closeEnoughSqr = (minDistance + 5f) * (minDistance + 5f);

        for (int i = 0; i < AllCovers.Count; i++)
        {
            bl_AICoverPoint coverPoint = AllCovers[i];
            if (coverPoint == null)
            {
                AllCovers.RemoveAt(i--);
                continue;
            }

            float distanceToCoverPointSqr = (fromPosition - coverPoint.Position).sqrMagnitude;

            if (distanceToCoverPointSqr >= minDistanceSqr && distanceToCoverPointSqr < nearestDistanceSqr)
            {
                nearestSafeCoverPoint = coverPoint;
                nearestDistanceSqr = distanceToCoverPointSqr;

                if (distanceToCoverPointSqr < closeEnoughSqr) // if the distance is close enough, break the loop
                {
                    break;
                }
            }
        }

        return nearestSafeCoverPoint;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="coverSource"></param>
    /// <returns></returns>
    public bl_AICoverPoint CheckCoverUsage(bl_AICoverPoint coverSource)
    {
        if (coverSource == null) return null;

        // If this cover has been used recently, try to find another one
        if (coverSource.lastUseTime > 0 && (Time.time - coverSource.lastUseTime) <= Mathf.Max(0, UsageTime))
        {
            if (coverSource.HasNeighbords())
            {
                var neighbord = coverSource.TryGetAvailableNeighbord();
                if (neighbord == null)
                    neighbord = coverSource.NeighbordPoints[Random.Range(0, coverSource.NeighbordPoints.Count)];

                coverSource = neighbord;
            }
            else
            {
                if (onlyAllowOneBotPerCover) coverSource = null;
            }
        }

        if (coverSource == null) return null;

        coverSource.lastUseTime = Time.time;
        return coverSource;
    }

    private static bl_AICovertPointManager _instance;
    public static bl_AICovertPointManager Instance
    {
        get
        {
            if (_instance == null) { _instance = FindAnyObjectByType<bl_AICovertPointManager>(); }
            return _instance;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Fix Points")]
    public void FixedFloorPos()
    {
        bl_AICoverPoint[] sp = this.FindObjects<bl_AICoverPoint>();
        for (int i = 0; i < sp.Length; i++)
        {
            Transform t = sp[i].transform;
            var ray = new Ray(t.position + t.up, Vector3.down);
            if (Physics.Raycast(ray, out RaycastHit r, 100))
            {
                t.position = r.point;
            }
        }
    }

    [ContextMenu("Calculate Neighbors")]
    public void CalcuNeighbords()
    {
        bl_AICoverPoint[] allCovers = this.FindObjects<bl_AICoverPoint>();
        for (int i = 0; i < allCovers.Length; i++)
        {
            allCovers[i].NeighbordPoints.Clear();
            for (int e = 0; e < allCovers.Length; e++)
            {
                if (allCovers[i] == allCovers[e]) continue;
                if (Vector3.Distance(allCovers[i].transform.position, allCovers[e].transform.position) <= maxNeighbordDistance)
                {
                    allCovers[i].NeighbordPoints.Add(allCovers[e]);
                }
            }
            UnityEditor.EditorUtility.SetDirty(allCovers[i]);
        }
    }
#endif
}

#if UNITY_EDITOR
[CustomEditor(typeof(bl_AICovertPointManager))]
public class bl_AICovertPointManagerEditor : Editor
{
    bl_AICovertPointManager script;

    private void OnEnable()
    {
        script = (bl_AICovertPointManager)target;
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        GUILayout.Space(10);

        if (GUILayout.Button("Bake Neighbors points"))
        {
            script.CalcuNeighbords();
        }
        if (GUILayout.Button("Align points to floor"))
        {
            script.FixedFloorPos();
        }
    }

}
#endif