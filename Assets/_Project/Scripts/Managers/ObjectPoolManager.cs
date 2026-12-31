using System.Collections.Generic;
using UnityEngine;

public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance;

    // String tabanlý benzersiz bir ID kullanacaðýz
    private readonly Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        // GetInstanceID yerine prefab adýný anahtar (key) olarak kullanýyoruz
        string key = prefab.name;

        if (!poolDictionary.ContainsKey(key))
        {
            poolDictionary[key] = new Queue<GameObject>();
        }

        GameObject obj = null;

        while (poolDictionary[key].Count > 0 && (!obj || obj.activeSelf))
        {
            obj = poolDictionary[key].Dequeue();
        }

        if (!obj || obj.activeSelf)
        {
            obj = Instantiate(prefab, position, rotation);
            PooledObject pooledTag = obj.GetComponent<PooledObject>();
            if (pooledTag == null) pooledTag = obj.AddComponent<PooledObject>();
            pooledTag.prefabKey = key;
        }
        else
        {
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
        }

        return obj;
    }

    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        PooledObject pooledTag = obj.GetComponent<PooledObject>();
        if (pooledTag != null && poolDictionary.ContainsKey(pooledTag.prefabKey))
        {
            if (!obj.activeSelf) return;
            obj.SetActive(false);
            poolDictionary[pooledTag.prefabKey].Enqueue(obj);
        }
        else
        {
            Destroy(obj);
        }
    }
}

public class PooledObject : MonoBehaviour
{
    [HideInInspector] public string prefabKey;
}