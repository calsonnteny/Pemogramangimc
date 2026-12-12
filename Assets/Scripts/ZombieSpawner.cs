using UnityEngine;

/// Mengatur jumlah, posisi, dan jenis zombie di tiap zona (acak ringan tiap run).
public class ZombieSpawner : MonoBehaviour
{
    public void Spawn(StageDef s, Transform parent, System.Func<float, float> heightAt)
    {
        foreach (var z in s.zones)
        {
            int count = Random.Range(s.minZ, s.maxZ + 1);
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(z.x, z.y);
                bool big = Random.value < s.bigChance;
                ZombieHit.Spawn(big ? ZombieType.Besar : ZombieType.Biasa,
                                new Vector2(x, heightAt(x)), z.x, z.y, heightAt, parent);
            }
        }
    }
}
