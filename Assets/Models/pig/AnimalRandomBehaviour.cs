using UnityEngine;

public class AnimalRandomBehaviour : MonoBehaviour
{
    public Animator anim;
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float changeIntervalMin = 2f;
    public float changeIntervalMax = 5f;

    private float timer;
    private float currentSpeed;

    void Start()
    {
        SetRandomState();
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            SetRandomState();
        }

        // 动物移动（随机方向）
        if (currentSpeed > 0)
        {
            transform.Translate(transform.forward * currentSpeed * Time.deltaTime);
        }

        anim.SetFloat("Speed", currentSpeed);
    }

    void SetRandomState()
    {
        // 随机选：0=待机，1=走路，2=跑步
        int rand = Random.Range(0, 3);
        if (rand == 0)
        {
            currentSpeed = 0;
        }
        else if (rand == 1)
        {
            currentSpeed = walkSpeed;
            // 随机转向
            transform.Rotate(0, Random.Range(-90f, 90f), 0);
        }
        else
        {
            currentSpeed = runSpeed;
            transform.Rotate(0, Random.Range(-90f, 90f), 0);
        }

        // 随机多久之后再换动作
        timer = Random.Range(changeIntervalMin, changeIntervalMax);
    }
}
