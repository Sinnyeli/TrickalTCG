"""Extra cards and mechanics for exploring deck archetypes (analysis only)."""
import importlib.util, random, collections
spec = importlib.util.spec_from_file_location('bs', __import__('os').path.join(__import__('os').path.dirname(__file__), '..', 'balance_sim.py'))
bs = importlib.util.module_from_spec(spec); spec.loader.exec_module(bs)
bs.SECOND_BONUS_TURNS = 3
C, M, S, A, Game, Unit = bs.C, bs.M, bs.S, bs.A, bs.Game, bs.Unit

# ------------------------------------------------------------------ cards
# Ghost (all 우회)
M('M_BLANKET_GHOST', '이불령', 2, 2, 3, 'G', ('Bypass',))
M('M_SHAYDIA_FAN', '셰이디아 극성팬', 2, 3, 2, 'G', ('Bypass',))
M('A_KISHA', '키샤', 2, 2, 3, 'G', ('Bypass',))
M('A_XION', '시온', 2, 2, 2, 'G', ('Bypass',), bc_damage_unit=2)
M('A_LETHE', '레테', 3, 2, 4, 'G', ('Bypass',), bc_silence=True)
M('A_MAISON', '메이죵', 3, 3, 1, 'G', ('Bypass',), tutor='A_SARI')
M('A_SARI', '사리', 3, 2, 2, 'G', ('Bypass',), tutor='A_VEROO')
M('A_VEROO', '베루', 3, 1, 3, 'G', ('Bypass',), tutor='A_MAISON')
M('A_VELA', '벨라', 3, 2, 1, 'G', ('Bypass',), bc_transform='M_PUMPKIN')
M('A_SPEAKI', '스피키', 3, 1, 1, 'G', ('Bypass',), bc_copy_stats=True)
M('A_SELENE', '셀린', 4, 3, 5, 'G', ('Bypass', 'Taunt'))
M('A_BARONG', '바롱', 5, 3, 3, 'G', ('Bypass',), barong=True)
M('A_RIM', '림', 5, 2, 6, 'G', ('Bypass',), bc_set_lowest=True)
# Dragon
M('M_MOKDORYONG', '목도룡', 1, 1, 1, 'D', bc_damage_any=1)
M('A_KIDIAN', '키디언', 3, 4, 2, 'D', ('Rush',))
M('A_PYRA', '피라', 3, 2, 3, 'D', bc_next_discount=2)
M('M_MUSCLE_DRAGON', '근육인데용', 3, 4, 4, 'D')
M('A_JADE', '제이드', 4, 3, 4, 'D', bc_ramp=1)
M('A_OPAL', '오팔', 4, 5, 8, 'D', opal=True)
M('A_VIVI', '비비', 4, 2, 6, 'D', vivi=True)
M('M_GIREOYONG', '길어용', 4, 3, 6, 'D')
M('A_ANNETTE', '아네트', 5, 4, 6, 'D', bc_force_attack=True)
M('A_NETTY', '네티', 5, 5, 6, 'D', bc_free_equip=True)
M('A_THYST', '시스트', 4, 2, 3, 'D', create_random=['AR_OLDWOOD_DAGGER', 'AR_DIAMOND_BRACELET', 'AR_STEEL_GREATSWORD', 'AR_SCALE_ARMOR', 'AR_LEATHER_ARMOR', 'AR_COMBAT_MANUAL'])
M('A_SYLVIA', '실비아', 6, 4, 9, 'D', ('Taunt', 'Endure'))
M('A_DAYA', '다야', 6, 7, 8, 'D')
M('A_RUDD', '루드', 7, 8, 8, 'D', rudd=True)
# Elemental / Elf control
M('A_BLANCHE', '블랑셰', 4, 3, 4, 'E', bc_damage_equal_attack=True)
M('A_NICOLE', '니콜', 4, 4, 4, 'E', on_attack_aoe=1)
M('A_GAVIA', '가비아', 5, 3, 6, 'E', on_damaged_aoe=1)
M('A_RAIKA', '라이카', 4, 3, 3, 'E', ('Shock',))
M('A_NAIA', '나이아', 5, 3, 4, 'E', bc_bounce=True)
M('A_UI', '우이', 7, 5, 5, 'E', bc_silence_all=True)
M('A_KANNA', '칸나', 5, 5, 4, 'L', bc_damage_unit=3)
M('A_ALETTE', '알레트', 3, 2, 5, 'L', ('Taunt', 'Endure'))
M('A_HILDE', '힐데', 4, 2, 5, 'L', bc_heal_hero=4)
M('A_CATHY', '캐시', 3, 2, 2, 'L', ('Shock', 'Stealth'))
# Sprite bread
M('A_RICOTA', '리코타', 3, 3, 3, 'S', turn_end_create='S_BREAD')
M('A_ASHUR', '에슈르', 4, 3, 5, 'S', res_create='S_BREAD')
M('A_PATRA', '파트라', 3, 3, 2, 'S', create=['S_MINT'])
M('A_MARIE', '마리', 3, 3, 3, 'S', bombs=3)
M('A_NERE', '네르', 4, 3, 3, 'S', sprite_hp_aura=1)
M('A_CHLOE', '클로에', 5, 3, 3, 'S', summon=['M_SEBASTIAN'])
M('M_SEBASTIAN', '세바스찬', 4, 0, 8, 'S', ('Taunt',))
S('S_MINT', '민트', 1, damage=2)
S('S_BOMB', '폭탄', 0)
# Equipment
A('AR_OLDWOOD_DAGGER', '고목나무 비수', 2, 3, 0)
A('AR_RUSTY_RED_SWORD', '녹슨 붉은검', 1, 3, -1)
A('AR_STEEL_GREATSWORD', '강철 대검', 3, 4, 0)
A('AR_DIAMOND_BRACELET', '다이아몬드 팔찌', 3, 1, 4)
A('AR_LEATHER_ARMOR', '가죽 갑옷', 2, 0, 4)
A('AR_GOLDEN_CROWN', '황금 왕관', 5, 2, 3, aura_others=(1, 0))
A('AR_COMBAT_MANUAL', '전투 지침서', 3, 4, 1)      # +2 more while attacking units, approximated as Attack
A('AR_SCALE_ARMOR', '비늘 갑옷', 3, 0, 5)          # -1 combat damage taken, approximated as Health
A('AR_ASSASSIN_MANUAL', '암살자의 비급', 3, 3, 0, kw='Bypass')
A('AR_BLESSED_PAULDRON', '축복받은 견갑', 3, 1, 3, kw='Taunt')
M('A_BANA', '바나', 3, 2, 3, 'B', bc_draw_artifact=True)
S('S_SLEEVE_IN', '소매 넣기', 2, free_equip=True)
# Hybrid helpers
M('A_MOMO', '모모', 3, 2, 2, 'B', summon=['A_MOMO_COPY'])
M('A_MOMO_COPY', '모모', 3, 2, 2, 'B')
M('M_HAETPAENGI', '햇팽이', 2, 2, 3)

# ------------------------------------------------------------------ mechanics
_orig_ab = Unit.ab
def _ab(self, k):
    return None if getattr(self, 'silenced', False) else _orig_ab(self, k)
Unit.ab = _ab

_orig_atk = Unit.atk
def _atk(self, g):
    if getattr(g, '_vivi_combat', False) and any(u.ab('vivi') for u in g.board[self.owner]):
        return max(0, self.maxhp(g))  # 비비: maximum Health
    return _orig_atk(self, g)
Unit.atk = _atk

def silence(s, u):
    u.silenced = True; u.atk_mod = min(0, u.atk_mod); u.hp_mod = min(0, u.hp_mod)
    u.kw = set(); u.stealth = False

def best_enemy(s, p, pred=lambda u: True):
    ts = [u for u in s.board[s.enemy(p)] if not u.stealth and u.hp(s) > 0 and pred(u)]
    return max(ts, key=lambda u: (u.atk(s) + u.hp(s), u.uid)) if ts else None

def damage_unit_choice(s, p, n):
    t = s.enemy_target(p, n)
    return t or best_enemy(s, p)

_orig_bc = Game.battlecry
def battlecry(s, p, u):
    e = s.enemy(p)
    if u.ab('tutor'):
        if u.ab('tutor') in s.decks[p]: s.decks[p].remove(u.ab('tutor')); s.add_hand(p, u.ab('tutor'))
    if u.ab('bc_damage_unit'):
        t = damage_unit_choice(s, p, u.ab('bc_damage_unit'))
        if t: s.damage(t, u.ab('bc_damage_unit'))
    if u.ab('bc_damage_any'):
        t = s.enemy_target(p, u.ab('bc_damage_any'))
        if t: s.damage(t, u.ab('bc_damage_any'))
        else: s.hero[e] -= u.ab('bc_damage_any')
    if u.ab('bc_damage_equal_attack'):
        t = best_enemy(s, p, lambda x: x.atk(s) >= x.hp(s)) or best_enemy(s, p)
        if t: s.damage(t, t.atk(s))
    if u.ab('bc_silence'):
        t = best_enemy(s, p)
        if t: silence(s, t)
    if u.ab('bc_silence_all'):
        for q in (0, 1):
            for x in s.board[q]:
                if x is not u: silence(s, x)
    if u.ab('bc_transform'):
        t = best_enemy(s, p)
        if t: t.d = C[u.ab('bc_transform')]; t.kw = set(t.d['kw']); t.atk_mod = t.hp_mod = t.dmg = 0
    if u.ab('bc_copy_stats'):
        cands = [x for q in (0, 1) for x in s.board[q] if x is not u]
        if cands:
            t = max(cands, key=lambda x: x.atk(s) + x.hp(s))
            u.atk_mod += t.atk(s) - u.atk(s); u.hp_mod += t.hp(s) - u.hp(s)
    if u.ab('bc_set_lowest'):
        vals = [v for q in (0, 1) for x in s.board[q] for v in (x.atk(s), x.hp(s))]
        lo = max(1, min(vals)) if vals else 1
        for q in (0, 1):
            for x in s.board[q]:
                if x is not u:
                    x.atk_mod += lo - x.atk(s); x.hp_mod += lo - x.maxhp(s); x.dmg = 0
    if u.ab('bc_bounce'):
        t = best_enemy(s, p)
        if t:
            s.board[e].remove(t); s.add_hand(e, t.d['id'])
    if u.ab('barong'):
        t = best_enemy(s, p)
        u.marked = t.uid if t else None
    if u.ab('bc_ramp'): s.maxmana[p] = min(bs.MAX_MANA, s.maxmana[p] + u.ab('bc_ramp'))
    if u.ab('bc_next_discount'): s.next_discount[p] += u.ab('bc_next_discount')
    if u.ab('bc_heal_hero'): s.hero[p] = min(bs.HERO_HP, s.hero[p] + u.ab('bc_heal_hero'))
    if u.ab('bc_force_attack'):
        allies = [x for x in s.board[p] if x is not u and x.atk(s) > 0]
        targets = [x for x in s.board[e] if not x.stealth]
        if allies and targets:
            a = max(allies, key=lambda x: x.atk(s)); a.attacks -= 1
            s.fight(a, s.r.choice(targets))
    if u.ab('bc_free_equip'):
        arts = [c for c in s.hands[p] if C[c]['kind'] == 'A']
        if arts:
            c = max(arts, key=lambda c: C[c]['cost']); s.hands[p].remove(c); equip(s, p, c, u)
    if u.ab('bc_draw_artifact'):
        arts = [c for c in s.decks[p] if C[c]['kind'] == 'A']
        if arts: c = arts[0]; s.decks[p].remove(c); s.add_hand(p, c)
    if u.ab('bombs'):
        for _ in range(u.ab('bombs')): s.decks[e].insert(s.r.randrange(len(s.decks[e]) + 1), 'S_BOMB')
    _orig_bc(s, p, u)
Game.battlecry = battlecry

def equip(s, p, cid, t):
    d = C[cid]
    s.gain(t, d['atk'], d['hp'])
    if d['ab'].get('kw'): t.kw.add(d['ab']['kw'])
    s.equipped_flags[p].append((t.uid, d)); s.refresh()

_orig_play = Game.play
def play(s, p, cid, from_cmd=False):
    if C[cid]['kind'] == 'A':
        s.mana[p] -= s.cost(p, cid); s.next_discount[p] = 0; s.hands[p].remove(cid)
        equip(s, p, cid, s.best_friend(p)); return
    _orig_play(s, p, cid, from_cmd)
Game.play = play

_orig_cast = Game.cast
def cast(s, p, cid):
    if C[cid]['ab'].get('free_equip'):
        arts = [c for c in s.hands[p] if C[c]['kind'] == 'A']
        if arts and s.board[p]:
            c = max(arts, key=lambda c: C[c]['cost']); s.hands[p].remove(c); equip(s, p, c, s.best_friend(p))
    _orig_cast(s, p, cid)
Game.cast = cast

_orig_can = Game.can_use
def can_use(s, p, cid):
    if C[cid]['ab'].get('free_equip'):
        return s.cost(p, cid) <= s.mana[p] and s.board[p] and any(C[c]['kind'] == 'A' and C[c]['cost'] > 2 for c in s.hands[p])
    if cid == 'S_BOMB': return False
    return _orig_can(s, p, cid)
Game.can_use = can_use

_orig_draw = Game.draw
def draw(s, p):
    if s.decks[p] and s.decks[p][0] == 'S_BOMB':
        s.decks[p].pop(0); s.hero[p] -= 3; _orig_draw(s, p); return
    _orig_draw(s, p)
Game.draw = draw

_orig_damage = Game.damage
def damage(s, u, n, src=None):
    if u.ab('opal') and n > 0: n += 1
    dealt = _orig_damage(s, u, n, src)
    if dealt and u.hp(s) > 0 and u.ab('on_damaged_aoe') and not getattr(s, '_aoe', False):
        s._aoe = True
        try:
            for x in list(s.board[s.enemy(u.owner)]): _orig_damage(s, x, u.ab('on_damaged_aoe'))
        finally: s._aoe = False
    return dealt
Game.damage = damage

_orig_gain = Game.gain
def gain(s, u, a, h):
    _orig_gain(s, u, a, h)
    if u.ab('rudd') and (a > 0 or h > 0) and not getattr(s, '_rudd', False):
        s._rudd = True
        try: _orig_gain(s, u, 1, 1)
        finally: s._rudd = False
Game.gain = gain

_orig_fight = Game.fight
def fight(s, a, t):
    if a.ab('on_attack_aoe'):
        for x in list(s.board[s.enemy(a.owner)]): s.damage(x, a.ab('on_attack_aoe'))
        s.cleanup()
        if t.hp(s) <= 0 or t not in s.board[t.owner]:
            a.attacks += 1; return
    s._vivi_combat = True
    try: _orig_fight(s, a, t)
    finally: s._vivi_combat = False
Game.fight = fight

_orig_face = Game.face
def face(s, a):
    if a.ab('on_attack_aoe'):
        for x in list(s.board[s.enemy(a.owner)]): s.damage(x, a.ab('on_attack_aoe'))
        s.cleanup()
    s._vivi_combat = True
    try: _orig_face(s, a)
    finally: s._vivi_combat = False
Game.face = face

_orig_refresh = Game.refresh
def refresh(s):
    _orig_refresh(s)
    for p in (0, 1):
        for src in s.board[p]:
            if src.ab('sprite_hp_aura'):
                for u in s.board[p]:
                    if u.race() == 'S': u.aura_hp += src.ab('sprite_hp_aura')
Game.refresh = refresh

_orig_cleanup = Game.cleanup
def cleanup(s):
    marked = [(u.owner, getattr(u, 'marked', None)) for p in (0, 1) for u in s.board[p] if u.ab('barong') and u.hp(s) <= 0]
    _orig_cleanup(s)
    for owner, uid in marked:
        for x in s.board[s.enemy(owner)]:
            if x.uid == uid: x.dmg += 999
    if marked: _orig_cleanup(s)
Game.cleanup = cleanup

_orig_after = Game.after_spell
def after_spell(s, p, cid):
    _orig_after(s, p, cid)
    for u in s.board[p]:
        if u.ab('res_create') and u.hp(s) > 0: s.add_hand(p, u.ab('res_create'))
Game.after_spell = after_spell

_orig_turn = Game.take_turn
def take_turn(s):
    p = s.turn
    _orig_turn(s)
    for u in s.board[p]:
        if u.ab('turn_end_create'): s.add_hand(p, u.ab('turn_end_create'))
Game.take_turn = take_turn

# ------------------------------------------------------------------ evaluation
OPPONENTS = ['쥬비 스웜', '채소 러시', '수인 트라이벌', '마녀 스펠슬링어']
def D(**kw): return [k for k, v in kw.items() for _ in range(v)]
def limit(c):
    if c == 'A_JUBEE': return 99
    return 3 if C[c]['kind'] == 'S' else 2
def score(cards, commander, N=400, seed=7, per=False):
    assert len(cards) == 30, len(cards)
    for c in set(cards): assert cards.count(c) <= limit(c), c
    bs.DECKS['_test'] = dict(commander=commander, cards=cards)
    w = g = 0; res = {}
    for o in OPPONENTS:
        (a, b), _, _ = bs.matchup('_test', o, N, seed=seed); w += a; g += N; res[o] = round(a / N * 100)
    return (round(w / g * 100), res) if per else round(w / g * 100)

def climb(start, commander, fixed, pool, iters=200, N=300, seed=1):
    rng = random.Random(seed)
    best = collections.Counter(start); bscore = score(list(best.elements()), commander, N)
    for _ in range(iters):
        cand = best.copy()
        outs = [c for c in cand if cand[c] > fixed.get(c, 0)]
        o = rng.choice(outs); i = rng.choice(pool)
        cand[o] -= 1; cand[i] += 1; cand = +cand
        if cand[i] > limit(i): continue
        sc = score(list(cand.elements()), commander, N)
        if sc >= bscore: best, bscore = cand, sc
    return best, bscore
