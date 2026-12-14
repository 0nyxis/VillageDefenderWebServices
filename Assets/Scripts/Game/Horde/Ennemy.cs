using UnityEngine;

public class Ennemy : MonoBehaviour
{
    [SerializeField] private int lifePoint;
    [SerializeField] private int damage;
    [SerializeField] private float speed;

    [SerializeField] private float timerAttack;
    float currentTimerAttack;

    Build goal;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        // The building in "goal" was destroyed, or it's the beginning of game
        if(goal == null)
        {
            // Look for nearest build
        }
        else
        {
            // First, we check if we're close to it
            if (Mathf.Abs(goal.transform.position.x - transform.position.x) <= 1 &&
                Mathf.Abs(goal.transform.position.y - transform.position.y) <= 1)
            {
                // Then, it's the attack logic
                if (currentTimerAttack <= 0)
                {
                    goal.lifePoint -= damage;
                    currentTimerAttack = timerAttack;
                }
                else
                {
                    currentTimerAttack -= Time.deltaTime;
                }
            }
            else
            {
                // Moving toward the goal
                if     (goal.transform.position.x - transform.position.x >  1) 
                    transform.position = new Vector3(transform.position.x + speed, transform.position.y, transform.position.z);
                else if(goal.transform.position.x - transform.position.x < -1) 
                    transform.position = new Vector3(transform.position.x - speed, transform.position.y, transform.position.z);
                else if(goal.transform.position.y - transform.position.y >  1) 
                    transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z + speed);
                else if(goal.transform.position.y - transform.position.y < -1) 
                    transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z - speed);

            }
        }
    }

    public void TakeDamage(int _damage)
    {
        lifePoint -= _damage;
    }
}
