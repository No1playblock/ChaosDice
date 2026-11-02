using System.Collections.Generic;
using UnityEngine;
namespace ChaosDice
{
    public sealed partial class ObjectPoolManager
    {
        private struct EchoProjectile
        {public ParticleSystem System;public uint Seed;public EnemyRuntime Life;public WaveSystem Wave;public float Remaining;}
        private readonly List<EchoProjectile> echoProjectiles=new List<EchoProjectile>(PROJECTILE_MAX_ACTIVE);
        private uint echoProjectileSeed=1700000000;
        private readonly Dictionary<ParticleSystem,Material> echoProjectileMaterials=new Dictionary<ParticleSystem,Material>();
        private void EnsureEchoProjectileTint(ParticleSystem system)
        {
            if(system==null||echoProjectileMaterials.ContainsKey(system))return;
            var renderer=system.GetComponent<ParticleSystemRenderer>();
            var shader=Resources.Load<Shader>("Combat/DoubleStrikeProjectile");
            if(renderer==null||renderer.sharedMaterial==null||shader==null)return;
            var material=new Material(renderer.sharedMaterial){shader=shader,name="Runtime double strike projectile tint"};
            renderer.sharedMaterial=material;echoProjectileMaterials.Add(system,material);
        }
        private void TrackEchoProjectile(in PendingProjectileVfx pending,uint seed,float duration)
        {
            if(pending.ExpectedLife==null)return;
            echoProjectiles.Add(new EchoProjectile {System=pending.ParticleSystem,Seed=seed,Life=pending.ExpectedLife,Wave=pending.ExpectedWave,Remaining=duration});
        }
        private void UpdateEchoProjectiles(float deltaTime)
        {
            for(var i=echoProjectiles.Count-1;i>=0;i--)
            {
                var item=echoProjectiles[i];item.Remaining-=Mathf.Max(0,deltaTime);
                var invalid=item.Wave==null||!item.Wave.ContainsEnemy(item.Life)||item.Life.Hp<=0;
                if(invalid && item.System!=null)
                {
                    var count=item.System.GetParticles(projectileCullBuffer);
                    for(var p=0;p<count;p++)if(projectileCullBuffer[p].randomSeed==item.Seed)
                    {projectileCullBuffer[p]=projectileCullBuffer[count-1];item.System.SetParticles(projectileCullBuffer,count-1);break;}
                }
                if(invalid||item.Remaining<=0)echoProjectiles.RemoveAt(i);else echoProjectiles[i]=item;
            }
        }
    }
}
