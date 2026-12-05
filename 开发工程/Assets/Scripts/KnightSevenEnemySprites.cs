using UnityEngine;

public partial class KnightLevel
{
    const float MobRecoilTime = .28f;
    MobArt meleeArt, rangedArt;

    // Atlas order follows the supplied action sequences. Melee recoil uses the
    // upright stagger at the start of the butcher's fall.
    sealed class MobArt
    {
        public readonly Sprite[] idle, walk, melee, shot, hurt, death;

        public MobArt(bool ranged)
        {
            var texture = Resources.Load<Texture2D>("SevenEnemies/" + (ranged ? "ranged" : "melee"));
            int next = 0;
            Sprite[] ReadClip(int count)
            {
                var clip = new Sprite[count];
                for (int i = 0; i < count; i++, next++)
                {
                    const int cell = 192;
                    var rect = new Rect(next % 8 * cell, texture.height - (next / 8 + 1) * cell, cell, cell);
                    clip[i] = Sprite.Create(texture, rect, new Vector2(.5f, 2f / cell), 56f, 0, SpriteMeshType.FullRect);
                }
                return clip;
            }

            idle = ReadClip(ranged ? 4 : 16);
            walk = ReadClip(ranged ? 8 : 16);
            melee = ReadClip(ranged ? 8 : 16);
            if (ranged)
            {
                shot = ReadClip(8);
                hurt = ReadClip(6);
                death = ReadClip(5);
            }
            else
            {
                death = ReadClip(16);
                hurt = new[] { death[2], death[4], death[6], death[7] };
            }
        }
    }

    static Sprite MobPose(Sprite[] clip, float progress) =>
        clip[Mathf.Clamp(Mathf.FloorToInt(progress * clip.Length), 0, clip.Length - 1)];

    void PresentSevenMob(SevenEnemy enemy)
    {
        var foe = enemy.foe;
        var art = enemy.art;
        var sprite = enemy.sprite;
        foe.root.position = new Vector3(foe.x, foe.y, -1.6f);
        foe.root.gameObject.SetActive(foe.hp > 0 || foe.state == 4 && clock < enemy.deathAt + .75f);
        if (!foe.root.gameObject.activeSelf) return;

        float hitAge = clock - enemy.hitAt;
        bool hurt = hitAge >= 0 && hitAge < MobRecoilTime;
        sprite.sharedMaterial = hurt && hitAge < .065f ? sevenHeroHitFlashMaterial : sevenHeroNormalMaterial;
        sprite.flipX = (hurt ? enemy.hitFacing : enemy.rammer && enemy.moving ? enemy.moveFacing : foe.face) > 0;
        sprite.transform.localPosition = Vector3.zero;
        if (hurt)
        {
            float travel = hitAge < .075f ? Mathf.SmoothStep(0, 1, hitAge / .075f) :
                1 - Mathf.SmoothStep(0, 1, (hitAge - .075f) / (MobRecoilTime - .075f));
            float tremor = Mathf.Sin(hitAge * 125f) * Mathf.Clamp01(1 - hitAge / .14f) * .045f;
            sprite.transform.localPosition = Vector3.right * (enemy.hitDirection * (.32f * travel + tremor));
            sprite.sprite = MobPose(art.hurt, hitAge / MobRecoilTime);
        }
        else if (foe.hp <= 0)
        {
            float elapsed = Mathf.Max(0, clock - enemy.deathAt);
            float progress = art == meleeArt ? 7f / art.death.Length + elapsed : elapsed / .75f;
            sprite.sprite = MobPose(art.death, progress);
        }
        else if (!enemy.rammer && (foe.state == 1 || foe.state == 2 || foe.state == 3))
        {
            // The swing and projectile release sit at different frames in their source clips.
            float impact = enemy.shooting ? .75f : art == meleeArt ? .625f : .5f;
            float windup = enemy.shooting ? .88f : tuning.enemyWindup;
            float progress = foe.state == 1 ? impact * Mathf.Clamp01(foe.t / windup) :
                foe.state == 2 ? Mathf.Lerp(impact, .88f, foe.t / tuning.enemyActive) :
                Mathf.Lerp(.88f, 1, foe.t / tuning.enemyRecovery);
            sprite.sprite = MobPose(enemy.shooting ? art.shot : art.melee, progress);
        }
        else
        {
            bool charge = enemy.rammer && foe.state == 2;
            var clip = charge || enemy.moving ? art.walk : art.idle;
            float fps = charge ? 14 : art == meleeArt ? 12 : clip == art.walk ? 7 : 5;
            sprite.sprite = clip[Mathf.FloorToInt(foe.t * fps) % clip.Length];
        }
    }
}
