using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PickUpSpawner : MonoBehaviour
{
    [SerializeField] private GameObject goldCoin, healthGlobe, staminaGlobe, Gem;

    public void DropItems()
    {
        // Drop configured pickups (guard optional/unassigned slots per prefab)
        if (Gem != null) Instantiate(Gem, transform.position, Quaternion.identity);
        if (staminaGlobe != null) Instantiate(staminaGlobe, transform.position, Quaternion.identity);

        int randomNum = Random.Range(1, 4);

        if (randomNum == 1 && healthGlobe != null)
        {
            Instantiate(healthGlobe, transform.position, Quaternion.identity);
        }

        if (randomNum == 2 && staminaGlobe != null)
        {
            Instantiate(staminaGlobe, transform.position, Quaternion.identity);
        }

        if (randomNum == 3 && goldCoin != null)
        {
            int randomAmountOfGold = Random.Range(1, 4);

            for (int i = 0; i < randomAmountOfGold; i++)
            {
                Instantiate(goldCoin, transform.position, Quaternion.identity);
            }
        }
    }
}
