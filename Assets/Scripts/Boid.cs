using UnityEngine;
using System.Collections.Generic;

public class Boid : MonoBehaviour
{
    public Vector3 velocity;

    private BoidManager manager;
    // 缓存邻居列表，每帧只计算一次
    private List<Boid> cachedNeighbors = new List<Boid>();
    private bool neighborsCached;

    public void Initialize(BoidManager mgr, Vector3 initVelocity)
    {
        manager = mgr;
        velocity = initVelocity;
    }

    void Update()
    {
        if (manager == null) return;

        // 每帧重置邻居缓存
        neighborsCached = false;

        Vector3 acceleration = Vector3.zero;

        // 优先计算避障力
        Vector3 obstacleForce = GetObstacleAvoidance();
        acceleration += obstacleForce;

        // 避障时暂停Boids规则，避免力互相抵消导致鱼撞墙
        if (obstacleForce.sqrMagnitude < 0.01f)
        {
            acceleration += GetAlignment() * manager.alignmentWeight;
            acceleration += GetCohesion() * manager.cohesionWeight;
            acceleration += GetSeparation() * manager.separationWeight;
        }

        // 软边界力，防止鱼飞出活动范围
        acceleration += GetBoundsForce();

        // 更新速度
        velocity += acceleration * Time.deltaTime;

        // 限制速度范围
        float speed = velocity.magnitude;
        if (speed > manager.maxSpeed)
            velocity = velocity.normalized * manager.maxSpeed;
        if (speed < manager.minSpeed && speed > 0.001f)
            velocity = velocity.normalized * manager.minSpeed;

        // 更新位置
        transform.position += velocity * Time.deltaTime;

        // 更新朝向：让圆锥Y轴（鱼头）对齐速度方向
        if (velocity.sqrMagnitude > 0.001f)
        {
            // LookRotation让Z轴朝向速度方向，再旋转90度让Y轴朝前
            Quaternion targetRotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            targetRotation *= Quaternion.Euler(90f, 0f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, manager.rotationSpeed * Time.deltaTime);
        }
    }

    // 障碍物避障：向前方射出射线，碰到障碍物则依次增大偏移角度寻找安全方向
    Vector3 GetObstacleAvoidance()
    {
        // 沿速度方向（鱼头方向）发射射线
        Vector3 forwardDir = velocity.normalized;
        float rayDistance = manager.obstacleDetectionDistance;
        LayerMask obstacleLayer = manager.obstacleLayer;
        Vector3 origin = transform.position;

        // 前方无障碍，不需要避障
        bool hitForward = Physics.Raycast(origin, forwardDir, rayDistance, obstacleLayer);
        if (!hitForward)
            return Vector3.zero;

        float angleStep = manager.obstacleAngleStep;
        float maxAngle = manager.obstacleMaxAngle;
        int raysPerRing = manager.raysPerRing;

        // 依次增大偏移角度，在每层角度上均匀分布多条射线
        for (float angle = angleStep; angle <= maxAngle; angle += angleStep)
        {
            for (int i = 0; i < raysPerRing; i++)
            {
                float phi = (360f / raysPerRing) * i;

                // 先绕right轴偏移angle度，再绕forward轴旋转phi度
                Vector3 dir = Quaternion.AngleAxis(angle, transform.right) * forwardDir;
                dir = Quaternion.AngleAxis(phi, forwardDir) * dir;
                dir.Normalize();

                // 找到第一条不与障碍物相交的射线，沿该方向转向
                if (!Physics.Raycast(origin, dir, rayDistance, obstacleLayer))
                {
                    Vector3 desiredDir = dir;
                    Vector3 desiredVelocity = desiredDir * manager.maxSpeed;
                    Vector3 steer = desiredVelocity - velocity;
                    if (steer.magnitude > manager.obstacleAvoidanceStrength)
                        steer = steer.normalized * manager.obstacleAvoidanceStrength;
                    return steer;
                }
            }
        }

        // 所有方向都有障碍物，原地掉头
        Vector3 escapeDir = -forwardDir;
        Vector3 escapeVel = escapeDir * manager.maxSpeed;
        Vector3 escapeSteer = escapeVel - velocity;
        if (escapeSteer.magnitude > manager.obstacleAvoidanceStrength)
            escapeSteer = escapeSteer.normalized * manager.obstacleAvoidanceStrength;
        return escapeSteer;
    }

    // 软边界力：鱼接近边界时受到推力，越靠近边界力越大
    Vector3 GetBoundsForce()
    {
        Vector3 pos = transform.position;
        Vector3 bounds = manager.boundsSize;
        float margin = manager.boundsMargin;
        float force = manager.boundsForce;

        Vector3 steer = Vector3.zero;

        // 每个轴独立计算：超出安全区（bounds - margin）后施加反向力
        if (pos.x > bounds.x - margin) steer.x -= force * ((pos.x - (bounds.x - margin)) / margin);
        else if (pos.x < -bounds.x + margin) steer.x += force * ((-bounds.x + margin - pos.x) / margin);

        if (pos.y > bounds.y - margin) steer.y -= force * ((pos.y - (bounds.y - margin)) / margin);
        else if (pos.y < -bounds.y + margin) steer.y += force * ((-bounds.y + margin - pos.y) / margin);

        if (pos.z > bounds.z - margin) steer.z -= force * ((pos.z - (bounds.z - margin)) / margin);
        else if (pos.z < -bounds.z + margin) steer.z += force * ((-bounds.z + margin - pos.z) / margin);

        return steer;
    }

    // 获取感知半径内的邻居，使用缓存避免重复计算
    List<Boid> GetNeighbors()
    {
        if (neighborsCached)
            return cachedNeighbors;

        cachedNeighbors.Clear();
        float perceptionRadius = manager.perceptionRadius;
        float perceptionRadiusSq = perceptionRadius * perceptionRadius;

        foreach (Boid other in manager.boids)
        {
            if (other == this) continue;

            Vector3 diff = other.transform.position - transform.position;
            if (diff.sqrMagnitude <= perceptionRadiusSq)
            {
                cachedNeighbors.Add(other);
            }
        }

        neighborsCached = true;
        return cachedNeighbors;
    }

    // 对齐规则：朝向邻居的平均速度方向转向
    Vector3 GetAlignment()
    {
        List<Boid> neighbors = GetNeighbors();
        if (neighbors.Count == 0) return Vector3.zero;

        Vector3 avgVelocity = Vector3.zero;
        foreach (Boid neighbor in neighbors)
        {
            avgVelocity += neighbor.velocity;
        }
        avgVelocity /= neighbors.Count;

        // 转向力 = 平均速度 - 当前速度，限制最大转向力
        Vector3 steer = avgVelocity - velocity;
        if (steer.magnitude > manager.alignmentStrength)
            steer = steer.normalized * manager.alignmentStrength;
        return steer;
    }

    // 凝聚规则：朝向邻居的质心移动
    Vector3 GetCohesion()
    {
        List<Boid> neighbors = GetNeighbors();
        if (neighbors.Count == 0) return Vector3.zero;

        Vector3 centerOfMass = Vector3.zero;
        foreach (Boid neighbor in neighbors)
        {
            centerOfMass += neighbor.transform.position;
        }
        centerOfMass /= neighbors.Count;

        Vector3 toCenter = centerOfMass - transform.position;
        Vector3 desired = toCenter.normalized * manager.maxSpeed;
        Vector3 steer = desired - velocity;
        if (steer.magnitude > manager.cohesionStrength)
            steer = steer.normalized * manager.cohesionStrength;
        return steer;
    }

    // 分离规则：与过近的邻居保持距离
    Vector3 GetSeparation()
    {
        List<Boid> neighbors = GetNeighbors();
        Vector3 steer = Vector3.zero;
        int count = 0;

        foreach (Boid neighbor in neighbors)
        {
            Vector3 diff = transform.position - neighbor.transform.position;
            float dist = diff.magnitude;
            if (dist < manager.separationDistance && dist > 0.001f)
            {
                // 距离越近，排斥力越大（反比于距离）
                steer += diff.normalized / dist;
                count++;
            }
        }

        if (count > 0)
        {
            steer /= count;
            steer = steer.normalized * manager.maxSpeed - velocity;
            if (steer.magnitude > manager.separationStrength)
                steer = steer.normalized * manager.separationStrength;
        }

        return steer;
    }
}
