using UnityEngine;

public partial class KnightLevel
{
    const float MobRecoilTime = .28f, MobFlashTime = .065f;

    static float EnemyRecoilOffset(float hitAge)
    {
        float travel = hitAge < .075f ? Mathf.SmoothStep(0, 1, hitAge / .075f) :
            1 - Mathf.SmoothStep(0, 1, (hitAge - .075f) / (MobRecoilTime - .075f));
        float tremor = Mathf.Sin(hitAge * 125f) * Mathf.Clamp01(1 - hitAge / .14f) * .045f;
        return .32f * travel + tremor;
    }
    MobArt meleeArt, rangedArt;

    // Chef frames are packed in rows of eight, with transparent margins trimmed.
    // Frame starts in milliseconds follow the source clips, including the held poses.
    static readonly int[] ChefIdle = { 0, 245, 441, 656, 882, 1166 };
    static readonly int[] ChefAttack = {
        0, 100, 200, 285, 355, 420, 485, 660, 730, 768,
        800, 844, 936, 1000, 1070, 1140, 1240, 1410, 1600, 1820
    };
    static readonly int[] ChefHurt = { 0, 32, 65, 110, 160, 218 };
    static readonly int[] ChefFall = { 0, 95, 185, 268, 346, 408, 460, 546, 635 };
    const float ChefFallTime = .8f;

    sealed class MobArt
    {
        public readonly Sprite[] idle, walk, melee, shot, hurt, death;

        public readonly Sprite projectile;

        public MobArt(bool ranged)
        {
            var texture = Resources.Load<Texture2D>("SevenEnemies/" + (ranged ? "ranged" : "melee"));
            int width = ranged ? 192 : 256;
            int height = ranged ? 192 : 160;
            var pivot = ranged ? new Vector2(.5f, 2f / 192) : new Vector2(152f / 256, 8f / 160);
            int next = 0;
            Sprite[] ReadClip(int count)
            {
                var clip = new Sprite[count];
                for (int i = 0; i < count; i++, next++)
                {
                    var rect = new Rect(next % 8 * width, texture.height - (next / 8 + 1) * height, width, height);
                    clip[i] = Sprite.Create(texture, rect, pivot, ranged ? 56f : 48f, 0, SpriteMeshType.FullRect);
                }
                return clip;
            }

            idle = ReadClip(ranged ? 4 : ChefIdle.Length);
            walk = ReadClip(ranged ? 8 : 16);
            melee = ReadClip(ranged ? 8 : ChefAttack.Length);
            if (ranged)
            {
                shot = ReadClip(8);
                // Frame 6 contains the airborne object. Keep transparent padding for its outline.
                Rect frame = shot[6].rect;
                projectile = Sprite.Create(texture, new Rect(frame.x + 23, frame.y + 86, 27, 20),
                    Vector2.one * .5f, 56, 0, SpriteMeshType.FullRect);
                shot[6] = shot[7]; // Show the empty hand when the independent projectile spawns.
            }
            hurt = ReadClip(ranged ? 6 : ChefHurt.Length);
            death = ReadClip(ranged ? 5 : ChefFall.Length);
        }
    }

    static Sprite MobPose(Sprite[] clip, float progress) =>
        clip[Mathf.Clamp(Mathf.FloorToInt(progress * clip.Length), 0, clip.Length - 1)];

    static Sprite ChefPose(Sprite[] clip, int[] starts, float ms)
    {
        int i = 0;
        while (i + 1 < starts.Length && ms >= starts[i + 1]) i++;
        return clip[i];
    }

    Sprite ChefSwing(SevenEnemy enemy)
    {
        // Follow the combat state even if a parry skips the active phase.
        var e = enemy.foe;
        float ms = e.state == 1 ? Mathf.Clamp(e.t / SevenEnemyWindup(enemy) * 800, 0, 799) :
            e.state == 2 ? 800 + Mathf.Clamp(e.t / tuning.enemyActive * 200, 0, 199) :
            1000 + e.t / SevenEnemyRecovery(enemy) * 1300;
        return ChefPose(enemy.art.melee, ChefAttack, ms);
    }

    void PresentSevenMob(SevenEnemy enemy)
    {
        var foe = enemy.foe;
        var art = enemy.art;
        var sprite = enemy.sprite;
        foe.root.position = new Vector3(foe.x, foe.y, -1.6f);
        bool chef = art == meleeArt;
        float deathTime = chef ? ChefFallTime : .75f;
        foe.root.gameObject.SetActive(foe.hp > 0 || foe.state == 4 && clock < enemy.deathAt + deathTime);
        if (!foe.root.gameObject.activeSelf) return;

        float hitAge = clock - enemy.hitAt;
        bool hurt = hitAge >= 0 && hitAge < MobRecoilTime;
        Material material = hurt && hitAge < MobFlashTime ? sevenHeroHitFlashMaterial : SevenActorMaterial;
        if (sprite.sharedMaterial != material) sprite.sharedMaterial = material;
        sprite.flipX = (hurt ? enemy.hitFacing : enemy.rammer && enemy.moving ? enemy.moveFacing : foe.face) > 0;
        sprite.transform.localPosition = Vector3.zero;
        sprite.transform.localRotation = Quaternion.identity;
        if (hurt)
        {
            sprite.transform.localPosition = Vector3.right * (enemy.hitDirection * EnemyRecoilOffset(hitAge));
            sprite.sprite = chef ? ChefPose(art.hurt, ChefHurt, hitAge * 1000) :
                MobPose(art.hurt, hitAge / MobRecoilTime);
        }
        else if (foe.hp <= 0)
        {
            float elapsed = Mathf.Max(0, clock - enemy.deathAt);
            sprite.sprite = chef ? ChefPose(art.death, ChefFall, elapsed * 1000) :
                MobPose(art.death, elapsed / deathTime);
        }
        else if (chef)
        {
            if (foe.state >= 1 && foe.state <= 3)
                sprite.sprite = ChefSwing(enemy);
            else if (enemy.moving)
                sprite.sprite = art.walk[Mathf.FloorToInt(foe.t * 12) % art.walk.Length];
            else
                sprite.sprite = ChefPose(art.idle, ChefIdle, foe.t * 1000 % 1333);
        }
        else if (enemy.rammer && foe.state == 1)
        {
            // Plant the feet and load the shoulder before the walking-cycle charge.
            sprite.sprite = art.walk[0];
            float remaining = SevenEnemyWindup(enemy) - foe.t;
            float lean = 1 - Mathf.SmoothStep(0, 1, remaining / .32f);
            sprite.transform.localRotation = Quaternion.Euler(0, 0, -foe.face * 9 * lean);
        }
        else if (!enemy.rammer && (foe.state == 1 || foe.state == 2 || foe.state == 3))
        {
            // The swing and projectile release sit at different frames in their source clips.
            float impact = enemy.shooting ? .75f : .5f;
            float windup = SevenEnemyWindup(enemy);
            float progress = foe.state == 1 ? impact * Mathf.Clamp01(foe.t / windup) :
                foe.state == 2 ? Mathf.Lerp(impact, .88f, foe.t / tuning.enemyActive) :
                Mathf.Lerp(.88f, 1, foe.t / tuning.enemyRecovery);
            sprite.sprite = MobPose(enemy.shooting ? art.shot : art.melee, progress);
        }
        else
        {
            bool charge = enemy.rammer && foe.state == 2;
            var clip = charge || enemy.moving ? art.walk : art.idle;
            float fps = charge ? 14 : clip == art.walk ? 7 : 5;
            sprite.sprite = clip[Mathf.FloorToInt(foe.t * fps) % clip.Length];
        }
    }
}
