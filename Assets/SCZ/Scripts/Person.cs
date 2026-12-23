using UnityEngine;
using V = UnityEngine.Vector3;
using static SCZ.Brush;

namespace SCZ
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Person
    {
        public const int Mint = 0x14f2ad, Red = 0xff4255, Navy = 0x112035, Cream = 0xfff4d2;
        public readonly Transform root, body, head, left, right, legL, legR, ring, guard, warning;
        readonly int role, shade, skin, hair, cloth, edge;
        readonly bool foe;
        readonly float offset, size;
        readonly Transform pose;
        readonly Animator anim;
        readonly bool hasModel, isTextured, isCobModel;
        float stride, prevAttack, prevHit, prevVault;
        bool animInit;

        static GameObject prefabPoncho, prefabCob, prefabAntidisturbio, prefabTommy;
        static GameObject prefabCaserita, prefabCivilHombre, prefabCivilOccidente, prefabHombreOccidente;
        static GameObject prefabLoboBipedo, prefabNaruto, prefabPercy, prefabHinata, prefabSakura;
        static RuntimeAnimatorController sharedController;
        static MaterialPropertyBlock mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        static GameObject LoadModel(string name) => Resources.Load<GameObject>("Characters/" + name);

        static GameObject ModelFor(int role, int variant, out bool textured, out bool isCob)
        {
            if (prefabPoncho == null) prefabPoncho = LoadModel("PonchoRojo");
            if (prefabCob == null) prefabCob = LoadModel("Cob");
            if (prefabAntidisturbio == null) prefabAntidisturbio = LoadModel("Antidisturbio");
            if (prefabTommy == null) prefabTommy = LoadModel("TommyVercetti");
            if (prefabCaserita == null) prefabCaserita = LoadModel("Caserita");
            if (prefabCivilHombre == null) prefabCivilHombre = LoadModel("CivilHombre");
            if (prefabCivilOccidente == null) prefabCivilOccidente = LoadModel("CivilOccidente");
            if (prefabHombreOccidente == null) prefabHombreOccidente = LoadModel("HombreOccidente");
            if (prefabLoboBipedo == null) prefabLoboBipedo = LoadModel("LoboBipedo");
            if (prefabNaruto == null) prefabNaruto = LoadModel("Naruto");
            if (prefabPercy == null) prefabPercy = LoadModel("Percy");
            if (prefabHinata == null) prefabHinata = LoadModel("Hinata");
            if (prefabSakura == null) prefabSakura = LoadModel("Sakura");

            textured = false;
            isCob = false;

            if (role >= 7)
            {
                int pick = Mathf.Abs(variant / 4 + variant);
                GameObject chosen = null;

                if (role == 8)
                {
                    // Lanzadores de piedra a distancia (OverhandThrow): Poncho Rojo + nuevos enemigos
                    chosen = (pick % 4) switch
                    {
                        0 => prefabPoncho,
                        1 => prefabCaserita,
                        2 => prefabCivilOccidente,
                        _ => prefabHombreOccidente
                    };
                }
                else if (role == 9)
                {
                    // Líderes del bloqueo
                    chosen = (pick % 3) switch
                    {
                        0 => prefabPoncho,
                        1 => prefabHombreOccidente,
                        _ => prefabCob
                    };
                }
                else
                {
                    // Primera línea del bloqueo: Cob + 4 nuevos enemigos
                    chosen = (pick % 5) switch
                    {
                        0 => prefabCob,
                        1 => prefabCivilHombre,
                        2 => prefabCaserita,
                        3 => prefabCivilOccidente,
                        _ => prefabHombreOccidente
                    };
                }

                chosen ??= prefabPoncho ?? prefabCob;
                textured = chosen == prefabCaserita || chosen == prefabCivilHombre ||
                           chosen == prefabCivilOccidente || chosen == prefabHombreOccidente;
                isCob = chosen == prefabCob;
                return chosen;
            }

            // Personajes aliados / barrio: cada uno de los 7 grupos tiene su propio modelo
            GameObject ally = role switch
            {
                0 => prefabNaruto,          // Vecinos
                1 => prefabPercy,           // Comerciantes
                2 => prefabSakura,          // Comparsa
                3 => prefabAntidisturbio,   // Guardia urbana
                4 => prefabHinata,          // Corredores
                5 => prefabTommy,           // Taller móvil
                6 => prefabLoboBipedo,      // La Barra
                _ => prefabNaruto ?? prefabTommy
            };
            ally ??= prefabTommy ?? prefabAntidisturbio;
            textured = ally == prefabNaruto || ally == prefabPercy || ally == prefabSakura ||
                       ally == prefabHinata || ally == prefabLoboBipedo;
            return ally;
        }

        public Person(Kit kit, Transform parent, int role, int variant, bool battle)
        {
            this.role = role;
            shade = variant % 4;
            foe = role >= 7;
            offset = variant * 2.81f;
            size = (role == 9 ? 1.15f : role == 3 ? 1.05f : role == 4 ? .95f : 1f) * (.975f + .016f * shade);
            skin = shade switch { 0 => 0xe89957, 1 => 0xb86740, 2 => 0xffb675, _ => 0x9c5033 };
            hair = shade == 1 ? 0x362233 : shade == 2 ? 0x593027 : 0x211c2a;
            edge = foe ? Red : Mint;
            cloth = foe ? (role == 9 ? 0xc2283e : role == 8 ? 0xe0283f : 0xe84d35) : Guide.Crews[role].color;
            string key = (foe ? "Rival " : "Barrio ") + role + "." + shade;
            root = Kit.Node(parent, key);
            pose = Kit.Node(root, "Postura");
            pose.localScale = V.one * size;

            var modelPrefab = ModelFor(role, variant, out isTextured, out isCobModel);
            if (modelPrefab != null)
            {
                hasModel = true;
                var modelObj = Object.Instantiate(modelPrefab, pose, false);
                modelObj.name = modelPrefab.name;
                modelObj.transform.localPosition = V.zero;
                modelObj.transform.localRotation = Quaternion.identity;
                modelObj.transform.localScale = V.one;

                anim = modelObj.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    if (anim.runtimeAnimatorController == null)
                    {
                        sharedController ??= Resources.Load<RuntimeAnimatorController>("Characters/FighterAnimator");
                        anim.runtimeAnimatorController = sharedController;
                    }
                    anim.applyRootMotion = false;
                    anim.cullingMode = battle ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;
                    anim.Play("Idle", 0, (variant % 7) * 0.13f);
                    anim.Update(0.02f);
                }

                // Tinte por equipo/rol solo en modelos sin textura propia; los modelos texturizados conservan su textura original
                mpb ??= new MaterialPropertyBlock();
                Color c;
                if (isTextured)
                {
                    c = Color.white;
                }
                else
                {
                    c = Ink(cloth);
                    if (foe)
                    {
                        if (role == 8) c = Ink(0xd82238);
                        else if (role == 9) c = Ink(0xb0192b);
                        else c = Color.Lerp(Ink(0xe64e32), Ink(0xc93529), shade * 0.25f);
                    }
                    else
                    {
                        c = Color.Lerp(c, Color.white, shade * 0.06f);
                    }
                }

                foreach (var smr in modelObj.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    smr.SetPropertyBlock(mpb);
                }
            }
            else
            {
                body = kit.Piece(pose, key + " camisa", Torso, new V(0, .64f, 0));
                head = kit.Piece(body, key + " rostro", Face, new V(0, .89f, 0));
                left = kit.Piece(body, key + " brazo I", b => Arm(b, -1), new V(-.355f, .51f, 0));
                right = kit.Piece(body, key + " brazo D", b => Arm(b, 1), new V(.355f, .51f, 0));
                legL = kit.Piece(pose, key + " pie I", b => Leg(b, -1), new V(-.171f, .63f, 0));
                legR = kit.Piece(pose, key + " pie D", b => Leg(b, 1), new V(.171f, .63f, 0));
            }

            if (!battle) return;
            ring = kit.Piece(root, "Pie " + edge, b =>
            {
                b.Arc(V.zero, .626f, .112f, Navy, 0, 360, 26);
                b.Arc(new V(0, .009f, 0), .604f, .075f, edge, 0, 360, 26);
            }, new V(0, .01f, 0), true);
            guard = kit.Piece(root, "Defensa", b =>
            {
                for (int j = 0; j < 4; j++)
                {
                    b.Arc(V.zero, .78f, .055f, 0x6de5ff, j * 90, j * 90 + 65, 9);
                    b.Arc(V.up * .57f, .72f, .04f, 0xb5f7ff, j * 90 + 25, j * 90 + 75, 8);
                }
            }, new V(0, .21f, 0), true);
            guard.gameObject.SetActive(false);
            if (role == 9)
            {
                warning = kit.Piece(root, "Aviso", b =>
                {
                    b.Arc(V.zero, 2.32f, .062f, 0xff692f);
                    for (int j = 0; j < 12; j++) b.Arc(V.up * .003f, 2.20f, .14f, Red, j * 30, j * 30 + 19, 4);
                }, new V(0, .032f, 0), true);
                warning.gameObject.SetActive(false);
            }
        }

        void Torso(Brush b)
        {
            int baseColor = role == 3 || role == 9 ? Navy : cloth;
            b.Profile(V.zero, baseColor, 10, new V(-.075f, .271f, .215f), new V(.12f, .348f, .246f),
                new V(.47f, .376f, .24f), new V(.58f, .278f, .218f), new V(.65f, .18f, .174f));
            b.Tube(new V(0, .54f, 0), new V(0, .79f, 0), .173f, .173f, skin, 10);
            b.Tube(new V(0, .55f, 0), new V(0, .62f, 0), .29f, .225f, edge, 10);
            b.Box(new V(0, .027f, 0), new V(.647f, .121f, .493f), Navy, .058f);
            b.Box(new V(.01f, .03f, .247f), new V(.157f, .085f, .024f), Cream, .01f);
            b.Tri(new V(-.20f, .575f, .19f), new V(.20f, .575f, .19f), new V(.04f, .34f, .284f), foe ? Navy : Cream);
            b.Box(new V(0, .31f, -.241f), new V(.335f, .077f, .042f), edge, .015f);
            b.Box(new V(0, .31f, -.246f), new V(.071f, .282f, .042f), edge, .015f);
        }

        void Face(Brush b)
        {
            b.Box(new V(0, 0, .026f), new V(.8f, .737f, .721f), skin, .215f);
            b.Ball(new V(0, .194f, -.078f), new V(.451f, .335f, .414f), hair, 12);
            b.Box(new V(0, .013f, -.21f), new V(.791f, .48f, .441f), hair, .16f);
        }

        void Arm(Brush b, int side)
        {
            b.Tube(V.zero, new V(.078f * side, -.27f, .061f), .152f, .122f, cloth);
            b.Tube(new V(.071f * side, -.25f, .055f), new V(.063f * side, -.42f, .268f), .116f, .113f, skin);
        }

        void Leg(Brush b, int side)
        {
            b.Tube(V.zero, new V(.036f * side, -.425f, 0), .168f, .121f, foe ? 0x39223d : 0x233653);
        }

        public void Idle(float time, bool cheer = false)
        {
            if (hasModel)
            {
                if (anim != null)
                {
                    anim.SetFloat("Speed", 0f);
                    anim.SetBool("Cheer", cheer);
                    if (!animInit && time <= 0.001f)
                    {
                        animInit = true;
                        anim.Update(0.05f);
                    }
                }
                return;
            }
            float s = Mathf.Sin(time * 2.63f + offset);
            pose.localPosition = V.up * (.024f * s + (cheer ? Mathf.Abs(Mathf.Sin(time * 6.3f + offset)) * .36f : 0));
            body.localRotation = Quaternion.Euler(3 + s * 2, 5 * s, 0);
            head.localRotation = Quaternion.Euler(-6 + 2 * s, 7 * s, -3 * s);
            left.localRotation = Quaternion.Euler(cheer ? -136 : -20 + s * 7, 0, cheer ? -29 : -8);
            right.localRotation = Quaternion.Euler(cheer ? -130 : -29 - s * 5, 0, cheer ? 30 : 12);
            legL.localRotation = Quaternion.Euler(2, 0, -5);
            legR.localRotation = Quaternion.Euler(-6, 0, 5);
        }

        public void Walk(float time, float speed, bool wave = false)
        {
            if (hasModel)
            {
                if (anim != null)
                {
                    anim.SetFloat("Speed", speed);
                    anim.SetBool("Cheer", wave);
                }
                return;
            }
            if (speed < .06f) { Idle(time, wave); return; }
            float w = Mathf.Sin(time + offset);
            float k = Mathf.Min(speed, 1);
            pose.localPosition = V.up * Mathf.Abs(w) * .093f * k;
            body.localRotation = Quaternion.Euler(2 + 8 * k, 10 * w * k, 0);
            head.localRotation = Quaternion.Euler(-4 - 6 * k, -7 * w * k, 2 * w);
            legL.localRotation = Quaternion.Euler(w * 37 * k, 0, -4);
            legR.localRotation = Quaternion.Euler(-w * 37 * k, 0, 4);
            left.localRotation = Quaternion.Euler(-14 - w * 31 * k, 0, -9);
            right.localRotation = Quaternion.Euler(wave ? -132 : -14 + w * 31 * k, 0, wave ? 32 : 10);
        }

        public void Animate(Fighter u, float time, float dt, bool selected, bool celebrate)
        {
            if (!u.alive)
            {
                float f = Mathf.Clamp01((time - u.outTime) * 1.65f);
                if (f >= 1) { root.gameObject.SetActive(false); return; }
                ring.gameObject.SetActive(false);
                if (warning) warning.gameObject.SetActive(false);
                guard.gameObject.SetActive(false);
                pose.localScale = V.one * (1 - f) * size;
                pose.localPosition = V.up * Mathf.Sin(f * Mathf.PI) * .72f;
                pose.localRotation = Quaternion.Euler(-f * 52, 360 * f, 0);
                return;
            }

            root.localPosition = new V(u.p.x, 0, u.p.y);
            if (u.aim.sqrMagnitude > .0001f)
                root.localRotation = Quaternion.Slerp(root.localRotation, Quaternion.LookRotation(new V(u.aim.x, 0, u.aim.y)), Mathf.Min(1, dt * 16));
            guard.gameObject.SetActive(u.block > 0 || u.stun > 0);
            if (warning) warning.gameObject.SetActive(u.wind > 0);
            ring.localScale = V.one * (selected ? 1.14f + .045f * Mathf.Sin(time * 9) : .92f);

            if (hasModel)
            {
                if (celebrate)
                {
                    pose.localPosition = V.zero;
                    Idle(time, true);
                    return;
                }

                // Cruce de escombros: Climb Up 1m (obstacle 1) y Safety Vault (obstacle 2)
                if (u.vault > 0f)
                {
                    float dur = u.obstacle == 1 ? 0.85f : 0.72f;
                    float p = 1f - Mathf.Clamp01(u.vault / dur);
                    float peak = u.obstacle == 1 ? 0.96f : 0.82f;
                    pose.localPosition = V.up * (Mathf.Sin(p * Mathf.PI) * peak);
                    if (anim != null && prevVault <= 0f)
                    {
                        anim.SetTrigger(u.obstacle == 1 ? "Climb" : "Vault");
                    }
                }
                else
                {
                    pose.localPosition = V.zero;
                }

                if (anim != null)
                {
                    anim.SetBool("Cheer", false);
                    float speedVal = u.velocity.magnitude;
                    float speedNorm = speedVal < .12f ? 0f : (speedVal > 2.45f || u.role == 4 ? .9f : .45f);
                    anim.SetFloat("Speed", speedNorm);

                    // Disparo de ataque: OverhandThrow (0) para piedras/objetos, lanzar_piedra (1) para Cob, Melee (2), Kick (3)
                    if (u.attack > prevAttack + .05f)
                    {
                        int attackKind;
                        if (u.range > 3f)
                        {
                            // Todos los lanzadores de piedra/objetos usan OverhandThrow (o lanzar_piedra si es Cob)
                            attackKind = isCobModel ? 1 : 0;
                        }
                        else if (u.role == 3 || u.role == 5 || u.role == 6)
                        {
                            attackKind = (u.id % 2 == 0) ? 3 : 2;
                        }
                        else if (u.role == 9)
                        {
                            attackKind = 3;
                        }
                        else if (u.rival)
                        {
                            // Enemigos cuerpo a cuerpo alternan golpe cercano y lanzamiento OverhandThrow
                            attackKind = (u.id % 3 == 0) ? 0 : 2;
                        }
                        else
                        {
                            attackKind = (u.id % 3 == 0) ? 0 : 2;
                        }
                        anim.SetInteger("AttackKind", attackKind);
                        anim.SetTrigger("Attack");
                    }

                    if (u.hit > prevHit + .03f && u.attack <= 0f && u.vault <= 0f)
                    {
                        anim.SetTrigger("Hit");
                    }
                }
                prevAttack = u.attack;
                prevHit = u.hit;
                prevVault = u.vault;
                return;
            }

            if (celebrate) { Idle(time, true); return; }
            float pace = Mathf.Clamp01(u.velocity.magnitude * .6f);
            stride += dt * (3 + pace * 8.4f);
            float walk = Mathf.Sin(stride + offset) * pace;
            float strike = Mathf.Sin(Mathf.Clamp01(u.attack / .39f) * Mathf.PI);
            float recoil = u.hit / .18f;
            float dizzy = u.stun > 0 ? Mathf.Sin(time * 18) : 0;
            float winding = u.wind > 0 ? 1 : 0;
            pose.localPosition = V.up * (Mathf.Abs(walk) * .116f + .017f * Mathf.Sin(time * 4 + offset) - winding * .081f);
            body.localRotation = Quaternion.Euler(6 + pace * 9 + strike * 20 - recoil * 33, 11 * walk - 22 * strike, 9 * dizzy);
            head.localRotation = Quaternion.Euler(-9 - pace * 7 - strike * 10 + recoil * 16, 13 * strike, 4 * walk - 7 * recoil);
            legL.localRotation = Quaternion.Euler(walk * 38, 0, -4);
            legR.localRotation = Quaternion.Euler(-walk * 38, 0, 4);
            left.localRotation = Quaternion.Euler(-22 - walk * 25 - strike * 15 - winding * 104, 0, -9);
            right.localRotation = Quaternion.Euler(-23 + walk * 25 - strike * (u.range > 3 ? 96 : 56) - winding * 105, 0, 12);
            right.localPosition = new V(.355f, .51f, strike * .282f);
        }
    }
}
