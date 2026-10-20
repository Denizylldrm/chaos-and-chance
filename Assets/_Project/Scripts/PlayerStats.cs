using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Can Ayarlarý")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    [Header("Hareket ve Zýplama Ayarlarý")]
    [Tooltip("Karakterin koþma hýzý")]
    public float moveSpeed = 10f;

    [Tooltip("Zýplama Þiddeti (Ne kadar yükseðe çýkacaðý)")]
    public float jumpForce = 4f;

    [Tooltip("Zýplama Uzaklýðý (Koþarak zýplarken ileri fýrlama gücü)")]
    public float jumpDistance = 8f;

    private void Awake()
    {
        currentHealth = maxHealth;
    }
}