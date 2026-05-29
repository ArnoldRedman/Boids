using UnityEngine;
using System.Collections.Generic;

public class BoidManager : MonoBehaviour
{
    [Header("Spawn Settings")]
    // 鱼的预制体，需要挂载Boid脚本或自动添加
    public GameObject boidPrefab;
    // 生成鱼的数量
    public int boidCount = 50;
    // 鱼群活动范围的半尺寸（实际范围 = -boundsSize ~ +boundsSize）
    public Vector3 boundsSize = new Vector3(30f, 20f, 30f);

    [Header("Speed Settings")]
    // 鱼的最小速度，防止鱼停下来
    public float minSpeed = 3f;
    // 鱼的最大速度，防止鱼飞太快
    public float maxSpeed = 8f;
    // 朝向插值速度，值越大转向越快
    public float rotationSpeed = 5f;

    [Header("Obstacle Avoidance")]
    // 障碍物检测射线的距离
    public float obstacleDetectionDistance = 5f;
    // 避障射线偏移角度的步进值
    public float obstacleAngleStep = 15f;
    // 避障射线最大偏移角度
    public float obstacleMaxAngle = 90f;
    // 每层角度上的射线数量（均匀分布在360度上）
    public int raysPerRing = 6;
    // 避障转向力的最大值
    public float obstacleAvoidanceStrength = 30f;
    // 障碍物所在的层级（默认第6层 = Obstacle层）
    public LayerMask obstacleLayer = 1 << 6;

    [Header("Boids Rules")]
    // 感知半径：鱼只能感知到这个范围内的邻居
    public float perceptionRadius = 8f;
    // 分离距离：与邻居小于此距离时触发分离力
    public float separationDistance = 3f;

    [Header("Rule Weights")]
    // 对齐规则的权重
    public float alignmentWeight = 1f;
    // 凝聚规则的权重
    public float cohesionWeight = 1f;
    // 分离规则的权重
    public float separationWeight = 1.5f;

    [Header("Rule Strengths")]
    // 对齐规则的最大转向力
    public float alignmentStrength = 2f;
    // 凝聚规则的最大转向力
    public float cohesionStrength = 1f;
    // 分离规则的最大转向力
    public float separationStrength = 3f;

    [Header("Bounds")]
    // 边界安全区的宽度，鱼进入此区域后开始受边界力
    public float boundsMargin = 5f;
    // 边界力的强度
    public float boundsForce = 10f;

    // 所有鱼的列表，运行时由SpawnBoids填充
    [HideInInspector]
    public List<Boid> boids = new List<Boid>();

    void Start()
    {
        SpawnBoids();
    }

    // 在活动范围内随机位置生成鱼群
    public void SpawnBoids()
    {
        for (int i = 0; i < boidCount; i++)
        {
            // 在bounds中心区域随机生成位置
            Vector3 randomPos = new Vector3(
                Random.Range(-boundsSize.x * 0.5f, boundsSize.x * 0.5f),
                Random.Range(-boundsSize.y * 0.5f, boundsSize.y * 0.5f),
                Random.Range(-boundsSize.z * 0.5f, boundsSize.z * 0.5f)
            );

            GameObject boidObj = Instantiate(boidPrefab, randomPos, Quaternion.identity);
            boidObj.transform.SetParent(transform);

            // 随机初始速度方向和大小
            Vector3 randomDir = Random.onUnitSphere;
            float randomSpeed = Random.Range(minSpeed, maxSpeed);
            Vector3 initVelocity = randomDir * randomSpeed;

            // 获取或添加Boid组件
            Boid boid = boidObj.GetComponent<Boid>();
            if (boid == null)
                boid = boidObj.AddComponent<Boid>();

            boid.Initialize(this, initVelocity);

            // 设置初始朝向，让Y轴（鱼头）对齐速度方向
            if (boid.velocity.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(boid.velocity.normalized, Vector3.up);
                targetRotation *= Quaternion.Euler(90f, 0f, 0f);
                boidObj.transform.rotation = targetRotation;
            }

            boids.Add(boid);
        }
    }

    void OnDrawGizmosSelected()
    {
        // 蓝色框：鱼群活动的外边界总范围
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Vector3.zero, boundsSize * 2f);

        // 黄色框：内安全区，鱼在此区域内不受边界力影响
        // 鱼进入黄色框与蓝色框之间的区域时，会被推回中心
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(Vector3.zero, (boundsSize - Vector3.one * boundsMargin) * 2f);
    }
}
