"""
Simplified TrickalTCG match simulator for the three sample decks.

Models the core rules (mana, draw, board 6, hand 7, hero 20 HP, Taunt, Rush, Bypass, Stealth,
Endure, Shock, First Strike, 2회 공격, summoning sickness, the commander hand) and the abilities
of every card that appears in the sample decks. It is NOT the Unity engine: the numbers are
estimates for balance discussion, not a substitute for playing the real game.
"""
import random, sys, statistics
from dataclasses import dataclass, field

HERO_HP, BOARD, HAND, START_HAND, MAX_MANA = 20, 6, 7, 5, 10
SECOND_BONUS_TURNS = 3  # --second-bonus N: the second player gets +1 mana on its first N turns

# ---------------------------------------------------------------- card table
# kind: M monster, S spell, A artifact. race: S sprite, E elemental, B beastfolk, V vegetable
C = {}
def M(id, name, cost, atk, hp, race='', kw=(), **ab): C[id] = dict(id=id, name=name, kind='M', cost=cost, atk=atk, hp=hp, race=race, kw=set(kw), ab=ab)
def S(id, name, cost, **ab): C[id] = dict(id=id, name=name, kind='S', cost=cost, ab=ab)
def A(id, name, cost, atk, hp, **ab): C[id] = dict(id=id, name=name, kind='A', cost=cost, atk=atk, hp=hp, ab=ab)

# Jubee swarm (Elemental)
M('A_JUBEE', '쥬비', 2, 1, 2, 'E', jubee=True)
M('M_DONGSEOK', '동석', 3, 1, 6, '', ('Taunt',))
M('M_LUPARU', '루파루', 2, 2, 3)
M('A_GUIN', '그윈', 3, 2, 4, 'B', draw=1)
M('A_BIGWOOD', '빅우드', 7, 4, 10, 'E', ('Taunt', 'Endure'))
M('A_CAESAR', '시저', 6, 4, 4, 'E', destroy_enemy=True)
S('S_SCHOLAR', '학자', 3, draw=2)
S('S_GROUP_PROMOTION', '단체 월반', 5, summon_from_deck=3)
S('S_SELF_IMPROVEMENT', '자기 계발', 1, buff=(1, 1))
A('AR_NERFLAG', '네르의 깃발', 3, 0, 0, aura_others=(1, 1))
# Vegetable rush (Sprite + Vegetable)
M('M_HANIPCHO', '한입초', 1, 2, 1, 'V')
M('M_SANSAMO', '산사모', 2, 3, 3, 'V')
M('M_GOMOGUJI', '고모구지', 2, 2, 4, 'V')
M('M_HOBAGING', '호바깅', 3, 3, 3, 'V', deathrattle_summon='M_PUMPKIN')
M('M_CUCUMBER', '오이', 1, 1, 1, 'V', ('Rush',))
M('M_CARROT', '당근', 1, 1, 1, 'V', ('Bypass',))
M('M_PUMPKIN', '호박', 1, 1, 1, 'S', ('Bypass',))
M('M_LOW_SUGAR_FAIRY', '저혈당 요정', 3, 2, 3, 'S', create_random=['M_CARROT', 'M_GOMOGUJI', 'M_HANIPCHO', 'M_HOBAGING', 'M_SANSAMO', 'M_CUCUMBER'])
M('M_HIGH_SUGAR_FAIRY', '고혈당 요정', 3, 3, 2, 'S', create=['S_BREAD'])
M('A_KAREN', '카렌', 3, 2, 4, 'S', on_damaged_summon='M_CARROT')
M('A_KYAROT', '캬롯', 4, 3, 4, 'S', ('Rush', 'Taunt'), buff_vegetables=(2, 2))
M('A_KYURI', '큐리', 5, 5, 2, 'S', cucumber_aura=True)
M('A_JOANNE', '죠안', 4, 3, 5, 'S', create=['S_BREAD', 'S_BREAD'], bread_on_sprite=True)
M('A_ERPIN', '에르핀', 5, 3, 4, 'S', eat_bread=True)
M('A_POLANG', '폴랑', 6, 3, 4, 'S', summon=['M_SPRITESOLDIER'] * 3, sprite_aura=(1, 1))
M('M_SPRITESOLDIER', '요정 병사', 1, 1, 1, 'S')
S('S_FARM', '농사짓기', 2, summon_random=['M_CARROT', 'M_CUCUMBER', 'M_GOMOGUJI', 'M_HANIPCHO', 'M_HOBAGING', 'M_SANSAMO'])
S('S_BREAD', '빵', 1, buff=(1, 1))
S('S_VANGUARD', '선봉대', 1, buff_leftmost=(3, 1))
S('S_HEALTHY_BODY', '건강한 신체', 2, buff=(2, 2))
# Beastfolk tribal
M('M_FURRY', '퍼리', 1, 2, 2, 'B')
M('A_MINX', '밍스', 2, 2, 2, 'B', battlecry_buff=(1, 1))
M('A_CHOPI', '쵸피', 2, 2, 2, 'B', on_attack_self=(1, 0))
M('A_DEHLIA', '델리아', 2, 2, 2, 'B', dehlia=True)
M('A_LUPO', '루포', 3, 3, 3, 'B', lupo=True)
M('A_EPICA', '에피카', 3, 2, 3, 'B', epica=True)
M('M_MEOGOM', '머곰', 3, 2, 5, 'B', ('Taunt',))
M('A_MARGO', '마고', 4, 3, 5, 'B', margo=True)
M('A_RAN', '란', 4, 4, 4, 'B', ran=True)
M('A_BUTTER', '버터', 4, 3, 3, 'B', ('Endure',), on_damaged_self=(1, 1))
M('A_LEON', '리온', 4, 2, 6, 'B', ('Taunt',), on_damaged_self=(1, 0))
M('A_SHURO', '슈로', 4, 3, 3, 'B', shuro=True)
M('A_TIG', '티그', 5, 4, 5, 'B', ('DoubleAttack',), on_attack_self=(1, 1))
M('A_DIANA', '디아나', 7, 6, 8, 'B', ('Taunt',), diana=True)
M('A_OUROS', '우로스', 8, 7, 7, 'B', ouros=True)
S('S_PROMOTION', '신분 상승', 2, buff=(2, 2))
# Witch spellslinger (공명 = resonance: fires on every friendly unit whenever you cast a spell)
M('A_AYA', '아야', 1, 1, 2, 'W', res_counter_draw=3)
M('A_MAKASHA', '마카샤', 3, 2, 2, 'W', create=['S_MAKASHA'] * 3)
M('A_PRICKLE', '프리클', 3, 2, 4, 'W', res_face=1)
M('A_ASANA', '아사나', 3, 3, 4, 'W', res_heal_atk=True)
M('A_LEVI', '레비', 3, 2, 2, 'W', levi=True)
M('A_LEVI_2', '레비(졸업)', 3, 4, 4, 'W')
M('A_SHERUM', '셰럼', 4, 3, 5, 'W', res_counter_copy=3)
M('A_VELVET', '벨벳', 4, 4, 4, 'W', res_self=(1, 0))
M('A_VARIE', '바리에', 5, 3, 6, 'W', recover_spells=2)
M('A_BELITA', '벨리타', 6, 4, 6, 'W', spell_discount=1)
S('S_MAKASHA', '이히히', 0, resonance_fodder=True)
M('A_INKLE', '잉클', 4, 3, 5, 'E', copy_hand_spells=True)
S('S_MEDITATION_TIME', '명상의 시간', 3, meditation=True)
S('S_APPRENTICE_MAGE', '견습마법사', 3, damage=3)
S('S_IGNORE_WEAK', '약자 무시', 2, destroy_low=3)
S('S_SUSPICIOUS_POTION', '수상한 물약', 1, create_random=['S_POSHER_BERSERK', 'S_POSHER_DEFENSE', 'S_POSHER_CAFFEINE'])
S('S_POSHER_BERSERK', '광전사 포션', 1, buff=(2, 0), self_damage=1)
S('S_POSHER_DEFENSE', '방어 포션', 1, buff=(-1, 2))
S('S_POSHER_CAFFEINE', '고카페인 드링크', 1, temp_buff=(2, 2), dies_at_turn_end=True)
S('S_STRAWBERRY_CAPSULE', '딸기맛 캡슐', 1, temp_buff=(3, 0))
S('S_SODA_CAPSULE', '소다맛 캡슐', 1, temp_buff=(0, 3))
S('S_OPEN_RUN', '오픈런', 2, next_card_discount=2)
S('S_MEMBERSHIP_CARD', '멤버십 카드', 1, membership=2)
S('S_WARM_HEART', '따뜻한 마음씨', 2, heal_hero=5)
S('S_LEVI_GRADUATION', '레비의 졸업식', 5, skip_turn=True)
S('S_PERSONAL_TRAINING', '개인 트레이닝', 2, buff=(1, 2))

DECKS = {
    '쥬비 스웜': dict(commander='A_CAESAR', cards=['A_JUBEE'] * 14 + ['M_DONGSEOK'] * 2 + ['M_MEOGOM'] * 2 + ['A_GUIN'] * 2 + ['S_SCHOLAR'] * 3 + ['S_GROUP_PROMOTION'] * 2 + ['S_SELF_IMPROVEMENT'] * 2 + ['A_BIGWOOD'] * 2 + ['AR_NERFLAG'] * 1),
    '채소 러시': dict(commander='A_KYAROT', cards=['M_HANIPCHO'] * 2 + ['M_SANSAMO'] * 2 + ['M_GOMOGUJI'] * 2 + ['M_HOBAGING'] * 2 + ['S_FARM'] * 3 + ['M_LOW_SUGAR_FAIRY'] * 2 + ['A_KAREN'] * 2 + ['A_KYAROT'] * 1 + ['A_KYURI'] * 2 + ['M_HIGH_SUGAR_FAIRY'] * 2 + ['A_JOANNE'] * 2 + ['A_ERPIN'] * 1 + ['S_VANGUARD'] * 3 + ['S_HEALTHY_BODY'] * 2 + ['A_POLANG'] * 2),
    '마녀 스펠슬링어': dict(commander='A_BELITA', cards=['A_AYA'] * 1 + ['M_FURRY'] * 2 + ['M_SANSAMO'] * 1 + ['A_MAKASHA'] * 2 + ['A_PRICKLE'] * 2 + ['A_ASANA'] * 2 + ['M_MEOGOM'] * 2 + ['A_SHERUM'] * 2 + ['A_VELVET'] * 2 + ['S_VANGUARD'] * 3 + ['S_SELF_IMPROVEMENT'] * 2 + ['S_MEMBERSHIP_CARD'] * 2 + ['S_SUSPICIOUS_POTION'] * 1 + ['S_HEALTHY_BODY'] * 3 + ['S_IGNORE_WEAK'] * 3),
    '수인 트라이벌': dict(commander='A_DIANA', cards=['M_FURRY'] * 2 + ['A_MINX'] * 2 + ['A_CHOPI'] * 2 + ['A_DEHLIA'] * 2 + ['A_LUPO'] * 2 + ['A_EPICA'] * 2 + ['M_MEOGOM'] * 2 + ['A_GUIN'] * 2 + ['A_MARGO'] * 2 + ['A_RAN'] * 2 + ['A_BUTTER'] * 2 + ['A_LEON'] * 1 + ['A_SHURO'] * 2 + ['A_TIG'] * 2 + ['S_PROMOTION'] * 2 + ['S_PERSONAL_TRAINING'] * 1),
}

# ---------------------------------------------------------------- runtime
_uid = [0]
@dataclass
class Unit:
    d: dict
    owner: int
    atk_mod: int = 0
    hp_mod: int = 0
    dmg: int = 0
    aura_atk: int = 0
    aura_hp: int = 0
    sick: bool = True
    rush_turn: bool = False
    attacks: int = 0
    stealth: bool = False
    kills: int = 0
    temp_atk: int = 0
    temp_hp: int = 0
    dies_eot: bool = False
    counters: dict = field(default_factory=dict)
    uid: int = field(default_factory=lambda: (_uid.__setitem__(0, _uid[0] + 1), _uid[0])[1])
    kw: set = field(default_factory=set)
    def __post_init__(self):
        self.kw = set(self.d['kw'])
        self.stealth = 'Stealth' in self.kw
    @property
    def base_atk(self): return self.d['atk']
    @property
    def base_hp(self): return self.d['hp']
    def atk(self, g):
        a = self.base_atk + self.atk_mod + self.aura_atk + self.temp_atk
        if self.d['id'] == 'M_CUCUMBER' and g.has(self.owner, 'cucumber_aura'): a = 5 + self.atk_mod + self.aura_atk
        return max(0, a)
    def maxhp(self, g):
        h = self.base_hp + self.hp_mod + self.aura_hp + self.temp_hp
        if self.d['id'] == 'M_CUCUMBER' and g.has(self.owner, 'cucumber_aura'): h = 2 + self.hp_mod + self.aura_hp
        return h
    def hp(self, g): return self.maxhp(g) - self.dmg
    def race(self): return self.d['race']
    def ab(self, k): return self.d['ab'].get(k)

class Game:
    def __init__(s, deckA, deckB, rng, first=0):
        s.r = rng
        s.decks = []
        s.hands = [[], []]
        s.cmd = []
        for dk in (deckA, deckB):
            cards = list(dk['cards']); rng.shuffle(cards); s.decks.append(cards)
            s.cmd.append(dk['commander'])
        s.board = [[], []]
        s.hero = [HERO_HP, HERO_HP]
        s.maxmana = [0, 0]; s.mana = [0, 0]
        s.turn = first; s.turns = 0
        s.second = 1 - first; s.second_turns = 0
        s.equipped_flags = [[], []]   # (unit uid, artifact data)
        s.graveyard = [[], []]        # spells cast, for 바리에
        s.last_spell = [None, None]
        s.spells_this_turn = [0, 0]
        s.next_discount = [0, 0]
        s.skip_next = [False, False]
        s.attacks_blocked_until = None  # 명상의 시간: nobody attacks until this side's next turn
        for p in (0, 1):
            for _ in range(START_HAND): s.draw(p)
    # ---- helpers
    def has(s, p, key): return any(u.ab(key) for u in s.board[p])
    def draw(s, p):
        if not s.decks[p]: return
        c = s.decks[p].pop(0)
        if len(s.hands[p]) < HAND: s.hands[p].append(c)
    def add_hand(s, p, cid):
        if len(s.hands[p]) < HAND: s.hands[p].append(cid)
    def enemy(s, p): return 1 - p
    def refresh(s):
        for p in (0, 1):
            for u in s.board[p]: u.aura_atk = u.aura_hp = 0
        for p in (0, 1):
            jub = sum(1 for u in s.board[p] if u.d['id'] == 'A_JUBEE')
            for u in s.board[p]:
                if u.d['id'] == 'A_JUBEE': u.aura_atk += jub; u.aura_hp += jub
            for src in s.board[p]:
                if src.ab('margo'):
                    for u in s.board[p]:
                        if u is not src and u.race() == 'B': u.aura_atk += 1
                if src.ab('sprite_aura'):
                    for u in s.board[p]:
                        if u is not src and u.race() == 'S': u.aura_atk += 1; u.aura_hp += 1
                if src.ab('ouros'):
                    for u in s.board[s.enemy(p)]: u.aura_atk -= 1; u.aura_hp -= 1
                    for u in s.board[p]:
                        if u.race() == 'B': u.aura_atk += 1; u.aura_hp += 1
            for uid, art in s.equipped_flags[p]:
                if any(u.uid == uid for u in s.board[p]) and art['ab'].get('aura_others'):
                    a, h = art['ab']['aura_others']
                    for u in s.board[p]:
                        if u.uid != uid: u.aura_atk += a; u.aura_hp += h
    def gain(s, u, a, h):
        """Permanent stat gain (fires Diana)."""
        u.atk_mod += a; u.hp_mod += h
        if (a > 0 or h > 0) and u.race() == 'B':
            for d in s.board[u.owner]:
                if d is not u and d.ab('diana'): d.atk_mod += 1
    def cleanup(s):
        changed = True
        while changed:
            changed = False
            s.refresh()
            for p in (0, 1):
                for u in list(s.board[p]):
                    if u.hp(s) <= 0:
                        s.board[p].remove(u); changed = True
                        s.equipped_flags[p] = [e for e in s.equipped_flags[p] if e[0] != u.uid]
                        tok = u.ab('deathrattle_summon')
                        if tok: s.summon(p, tok)
    def summon(s, p, cid, played=False):
        if len(s.board[p]) >= BOARD: return None
        u = Unit(C[cid], p)
        if 'Rush' in u.kw: u.rush_turn = True
        s.board[p].append(u)
        for e in s.board[p]:
            if e is not u and e.ab('epica'): s.gain(u, 1, 1)
            if e is not u and e.ab('bread_on_sprite') and u.race() == 'S': s.add_hand(p, 'S_BREAD')
        s.refresh()
        if played: s.battlecry(p, u)
        s.refresh()
        return u
    def damage(s, u, n, src=None):
        if n <= 0 or u.hp(s) <= 0: return 0
        if 'Endure' in u.kw: n -= 1
        if n <= 0: return 0
        u.dmg += n
        if u.hp(s) > 0:
            if u.ab('on_damaged_self'): s.gain(u, *u.ab('on_damaged_self'))
            if u.ab('on_damaged_summon'): s.summon(u.owner, u.ab('on_damaged_summon'))
        return n
    def best_friend(s, p, pred=lambda u: True):
        cands = [u for u in s.board[p] if pred(u)]
        return max(cands, key=lambda u: (u.atk(s) + u.hp(s), u.uid)) if cands else None
    def battlecry(s, p, u):
        g = s
        if u.ab('draw'): [s.draw(p) for _ in range(u.ab('draw'))]
        if u.ab('destroy_enemy') and s.board[s.enemy(p)]:
            t = max(s.board[s.enemy(p)], key=lambda x: x.atk(g) + x.hp(g)); t.dmg += 999
        if u.ab('create'): [s.add_hand(p, c) for c in u.ab('create')]
        if u.ab('create_random'): s.add_hand(p, s.r.choice(u.ab('create_random')))
        if u.ab('buff_vegetables'):
            for x in s.board[p]:
                if x.race() == 'V': s.gain(x, *u.ab('buff_vegetables'))
        if u.ab('summon'): [s.summon(p, c) for c in u.ab('summon')]
        if u.ab('battlecry_buff'):
            t = s.best_friend(p, lambda x: x is not u) or u
            s.gain(t, *u.ab('battlecry_buff'))
        if u.ab('dehlia') and any(x.d['id'] in ('A_GUIN', 'A_KOMI', 'A_BUTTER') for x in s.board[p]):
            s.gain(u, 1, 1); s.draw(p)
        if u.ab('lupo'):
            t = s.best_friend(p, lambda x: x is not u and x.race() == 'B')
            if t: n = 2 if t.d['id'] == 'A_TIG' else 1; s.gain(t, n, n)
        if u.ab('copy_hand_spells'):
            for c in [c for c in s.hands[p] if C[c]['kind'] == 'S']: s.add_hand(p, c)
        if u.ab('recover_spells'):
            for _ in range(u.ab('recover_spells')):
                if s.graveyard[p]: s.add_hand(p, s.graveyard[p].pop(s.r.randrange(len(s.graveyard[p]))))
        if u.ab('eat_bread'):
            n = s.hands[p].count('S_BREAD')
            s.hands[p] = [c for c in s.hands[p] if c != 'S_BREAD']
            s.gain(u, n, n)
        s.cleanup()
    # ---- playing cards
    def cast(s, p, cid):
        ab = C[cid]['ab']
        if 'draw' in ab: [s.draw(p) for _ in range(ab['draw'])]
        if 'summon_from_deck' in ab:
            for _ in range(ab['summon_from_deck']):
                idx = [i for i, c in enumerate(s.decks[p]) if C[c]['kind'] == 'M']
                if not idx or len(s.board[p]) >= BOARD: break
                c = s.decks[p].pop(s.r.choice(idx)); s.summon(p, c)
        if 'summon_random' in ab: s.summon(p, s.r.choice(ab['summon_random']))
        if 'buff' in ab:
            t = s.best_friend(p)
            if t: s.gain(t, *ab['buff'])
        if 'buff_leftmost' in ab and s.board[p]: s.gain(s.board[p][0], *ab['buff_leftmost'])
        if 'self_damage' in ab:
            t = s.best_friend(p)
            if t: s.damage(t, ab['self_damage'])
        if 'temp_buff' in ab:
            t = s.best_friend(p, lambda u: s.ready(u)) or s.best_friend(p)
            if t:
                t.temp_atk += ab['temp_buff'][0]; t.temp_hp += ab['temp_buff'][1]
                if ab.get('dies_at_turn_end'): t.dies_eot = True
        if 'damage' in ab:
            t = s.enemy_target(p, ab['damage'])
            if t: s.damage(t, ab['damage'])
            else: s.hero[s.enemy(p)] -= ab['damage']
        if 'destroy_low' in ab:
            ts = [u for u in s.board[s.enemy(p)] if u.atk(s) <= ab['destroy_low'] and not u.stealth]
            if ts: max(ts, key=lambda u: u.atk(s) + u.hp(s)).dmg += 999
        if 'create_random' in ab: s.add_hand(p, s.r.choice(ab['create_random']))
        if 'next_card_discount' in ab: s.next_discount[p] += ab['next_card_discount']
        if 'membership' in ab and s.hands[p]:
            c = max(s.hands[p], key=lambda x: C[x]['cost'])
            if C[c]['cost'] > 0:
                key = c + '~'
                if key not in C: C[key] = dict(C[c], id=key, cost=max(0, C[c]['cost'] - ab['membership']))
                s.hands[p][s.hands[p].index(c)] = key
        if 'heal_hero' in ab: s.hero[p] = min(HERO_HP, s.hero[p] + ab['heal_hero'])
        if 'face' in ab: s.hero[s.enemy(p)] -= ab['face']
        if 'ping_random_enemy' in ab:
            ts = [u for u in s.board[s.enemy(p)] if not u.stealth]
            if ts: s.damage(s.r.choice(ts), ab['ping_random_enemy'])
            else: s.hero[s.enemy(p)] -= ab['ping_random_enemy']
        if 'skip_turn' in ab: s.skip_next[s.enemy(p)] = True
        if 'meditation' in ab: s.attacks_blocked_until = p
        s.cleanup()
        s.after_spell(p, cid)
    def after_spell(s, p, cid):
        s.graveyard[p].append(cid); s.last_spell[p] = cid; s.spells_this_turn[p] += 1
        for u in list(s.board[p]):
            if u.hp(s) <= 0: continue
            if u.ab('res_face'): s.hero[s.enemy(p)] -= u.ab('res_face')
            if u.ab('res_ping'):  # 공명: 1 damage to a random enemy (unit or hero)
                ts = [x for x in s.board[s.enemy(p)] if not x.stealth and x.hp(s) > 0]
                k = s.r.randrange(len(ts) + 1)
                if k < len(ts): s.damage(ts[k], u.ab('res_ping'))
                else: s.hero[s.enemy(p)] -= u.ab('res_ping')
            if u.ab('res_self'): s.gain(u, *u.ab('res_self'))
            if u.ab('res_heal_atk'): u.dmg = max(0, u.dmg - 1); s.gain(u, 1, 0)
            for key, kind in (('res_counter_draw', 'draw'), ('res_counter_copy', 'copy')):
                if u.ab(key):
                    u.counters[key] = u.counters.get(key, 0) + 1
                    if u.counters[key] % u.ab(key) == 0:
                        if kind == 'draw': s.draw(p)
                        elif s.last_spell[p]: s.add_hand(p, s.last_spell[p])
            if u.ab('levi') and s.spells_this_turn[p] >= 5:
                kept = (u.atk_mod, u.hp_mod); u.d = C['A_LEVI_2']; u.atk_mod, u.hp_mod = kept
                s.add_hand(p, 'S_LEVI_GRADUATION')
        s.cleanup()
    def cost(s, p, cid):
        d = C[cid]; c = d['cost'] - s.next_discount[p]
        if d['kind'] == 'S': c -= sum(u.ab('spell_discount') or 0 for u in s.board[p])
        return max(0, c)
    def enemy_target(s, p, n):
        # Best enemy unit this damage kills; None means hit the hero.
        e = s.enemy(p)
        kill = [u for u in s.board[e] if not u.stealth and u.hp(s) <= n]
        return max(kill, key=lambda u: u.atk(s) + u.hp(s)) if kill else None
    def can_use(s, p, cid):
        d = C[cid]
        if s.cost(p, cid) > s.mana[p]: return False
        ab = d['ab']
        if 'destroy_low' in ab: return any(u.atk(s) <= ab['destroy_low'] and not u.stealth and u.atk(s) >= 2 for u in s.board[s.enemy(p)])
        if 'temp_buff' in ab or 'membership' in ab: return bool(s.board[p]) if 'temp_buff' in ab else len(s.hands[p]) > 1
        if 'heal_hero' in ab: return s.hero[p] <= HERO_HP - 5
        if 'resonance_fodder' in ab:  # hold free spells until a 공명 unit can use them (or the hand is full)
            return any(u.ab('res_face') or u.ab('res_self') or u.ab('res_counter_copy') or u.ab('res_counter_draw') or u.ab('res_heal_atk') for u in s.board[p]) or len(s.hands[p]) >= HAND
        if 'meditation' in ab: return len(s.board[s.enemy(p)]) > len(s.board[p]) or sum(u.atk(s) for u in s.board[s.enemy(p)]) >= 6
        if 'damage' in ab: return True  # kill a unit if possible, otherwise burn the hero
        if d['kind'] == 'M': return len(s.board[p]) < BOARD
        if d['kind'] == 'A': return bool(s.board[p])
        ab = d['ab']
        if 'buff' in ab or 'buff_leftmost' in ab: return bool(s.board[p])
        if 'summon_random' in ab or 'summon_from_deck' in ab: return len(s.board[p]) < BOARD
        return True
    def play(s, p, cid, from_cmd=False):
        d = C[cid]; s.mana[p] -= s.cost(p, cid); s.next_discount[p] = 0
        if from_cmd: s.cmd[p] = None
        else: s.hands[p].remove(cid)
        if d['kind'] == 'M': s.summon(p, cid, played=True)
        elif d['kind'] == 'S': s.cast(p, cid)
        else:
            t = s.best_friend(p)
            s.gain(t, d['atk'], d['hp']); s.equipped_flags[p].append((t.uid, d)); s.refresh()
    def main_phase(s, p):
        for _ in range(20):
            opts = [(c, False) for c in s.hands[p] if s.can_use(p, c)]
            if s.cmd[p] and s.can_use(p, s.cmd[p]): opts.append((s.cmd[p], True))
            if not opts: return
            # Spend mana greedily: highest cost first; cheap buffs/bread only once units exist.
            opts.sort(key=lambda o: (C[o[0]]['cost'], o[1], C[o[0]]['kind'] == 'M'), reverse=True)
            s.play(p, *opts[0])
    # ---- combat
    def can_be_attacked(s, p_def, target, attacker):
        if target.stealth: return False
        taunts = [u for u in s.board[p_def] if 'Taunt' in u.kw and not u.stealth]
        return not taunts or 'Taunt' in target.kw
    def can_hit_face(s, a):
        if a.rush_turn and a.sick: return False
        taunts = [u for u in s.board[s.enemy(a.owner)] if 'Taunt' in u.kw and not u.stealth]
        return not taunts or 'Bypass' in a.kw
    def ready(s, a):
        maxa = 2 if 'DoubleAttack' in a.kw else 1
        return a.attacks < maxa and (not a.sick or a.rush_turn)
    def fight(s, a, t):
        a.attacks += 1; a.stealth = False
        if a.ab('on_attack_self'): s.gain(a, *a.ab('on_attack_self'))
        if a.ab('ran'):
            o = [x for x in s.board[a.owner] if x is not a and x.race() == 'B']
            if o: s.gain(s.r.choice(o), 1, 1)
        s.refresh()
        da, dt = a.atk(s), t.atk(s)
        if 'FirstStrike' in a.kw:
            s.damage(t, da, a)
            if t.hp(s) > 0: s.damage(a, dt, t)
        else:
            s.damage(t, da, a); s.damage(a, dt, t)
        if 'Shock' in a.kw: t.dmg += 999
        if 'Shock' in t.kw: a.dmg += 999
        if t.hp(s) <= 0 and a.hp(s) > 0 and a.ab('shuro'):
            a.kills += 1; s.gain(a, 2, 2)
            if a.kills >= 3:
                kept = (a.atk_mod, a.hp_mod)
                a.d = C['A_OUROS']; a.kw = set(); a.atk_mod, a.hp_mod = kept; a.dmg = 0
        s.cleanup()
    def face(s, a):
        a.attacks += 1; a.stealth = False
        if a.ab('on_attack_self'): s.gain(a, *a.ab('on_attack_self'))
        s.refresh()
        s.hero[s.enemy(a.owner)] -= a.atk(s)
    def combat(s, p):
        e = s.enemy(p)
        if s.attacks_blocked_until is not None: return
        for _ in range(30):
            attackers = [a for a in s.board[p] if s.ready(a) and a.atk(s) > 0]
            if not attackers or min(s.hero) <= 0: return
            # Lethal check: everything that can go face.
            face_dmg = sum(a.atk(s) * ((2 if 'DoubleAttack' in a.kw else 1) - a.attacks) for a in attackers if s.can_hit_face(a))
            a = max(attackers, key=lambda x: x.atk(s))
            if face_dmg >= s.hero[e] and s.can_hit_face(a):
                s.face(a); continue
            targets = [t for t in s.board[e] if s.can_be_attacked(e, t, a)]
            # Value trade: kill something worth at least as much, ideally surviving.
            def score(t):
                kills = a.atk(s) >= t.hp(s) or 'Shock' in a.kw
                dies = t.atk(s) >= a.hp(s) or 'Shock' in t.kw
                if not kills: return -99
                return (t.atk(s) + t.hp(s)) - (0 if not dies else a.atk(s) + a.hp(s)) + (3 if 'Taunt' in t.kw else 0)
            best = max(targets, key=score) if targets else None
            if best and score(best) >= 0: s.fight(a, best); continue
            if s.can_hit_face(a): s.face(a); continue
            if targets:  # blocked by taunt: must hit it anyway
                s.fight(a, max(targets, key=lambda t: 'Taunt' in t.kw)); continue
            a.attacks = 9  # cannot do anything useful
    def take_turn(s):
        p = s.turn
        s.turns += 1
        s.spells_this_turn[p] = 0
        if s.attacks_blocked_until == p: s.attacks_blocked_until = None
        s.maxmana[p] = min(MAX_MANA, s.maxmana[p] + 1); s.mana[p] = s.maxmana[p]
        if p == s.second:
            s.second_turns += 1
            if s.second_turns <= SECOND_BONUS_TURNS: s.mana[p] += 1  # temporary extra mana
        for u in s.board[p]: u.sick = False; u.rush_turn = False; u.attacks = 0
        s.draw(p)
        s.main_phase(p)
        s.combat(p)
        s.main_phase(p)  # spend leftover mana after trades
        for u in s.board[p]:
            u.temp_atk = u.temp_hp = 0
            if u.dies_eot: u.dmg += 999
        s.next_discount[p] = 0
        s.cleanup()
        e = s.enemy(p)
        if s.skip_next[e]:
            s.skip_next[e] = False   # 레비의 졸업식: the opponent's turn is skipped
            s.turn = p
        else:
            s.turn = e
    def run(s, max_turns=60):
        while min(s.hero) > 0 and s.turns < max_turns:
            s.take_turn()
        if s.hero[0] <= 0 and s.hero[1] <= 0: return -1, s.turns
        if s.hero[1] <= 0: return 0, s.turns
        if s.hero[0] <= 0: return 1, s.turns
        return (0 if s.hero[0] > s.hero[1] else 1), s.turns

def check_decks():
    for n, d in DECKS.items():
        assert len(d['cards']) == 30, (n, len(d['cards']))
        for c in set(d['cards']):
            lim = 999 if c == 'A_JUBEE' else 3 if C[c]['kind'] == 'S' else 2
            assert d['cards'].count(c) <= lim, (n, c)

def matchup(a, b, games, seed=1):
    rng = random.Random(seed); wins = [0, 0]; first_wins = 0; lengths = []
    for i in range(games):
        first = i % 2
        g = Game(DECKS[a], DECKS[b], rng, first)
        w, t = g.run()
        if w >= 0: wins[w] += 1
        if w == first: first_wins += 1
        lengths.append(t)
    return wins, first_wins, statistics.mean(lengths)

if __name__ == '__main__':
    import argparse
    ap = argparse.ArgumentParser(description='Simulate the sample decks against each other.')
    ap.add_argument('games', nargs='?', type=int, default=2000, help='games per matchup')
    ap.add_argument('--second-bonus', type=int, default=3, help='second player +1 mana on its first N turns')
    ap.add_argument('--farm-cost', type=int, default=2, help='cost of 농사짓기')
    args = ap.parse_args()
    SECOND_BONUS_TURNS = args.second_bonus
    C['S_FARM']['cost'] = args.farm_cost
    check_decks()
    N = args.games
    names = list(DECKS)
    total = {n: [0, 0] for n in names}
    print(f'{N} games per matchup, alternating who goes first\n')
    for i, a in enumerate(names):
        for b in names[i:]:
            (wa, wb), fw, L = matchup(a, b, N)
            print(f'{a} vs {b}: {wa / N:.0%} : {wb / N:.0%}  | first player wins {fw / N:.0%} | avg {L / 2:.1f} turns each')
            if a != b:
                total[a][0] += wa; total[a][1] += N; total[b][0] += wb; total[b][1] += N
    print()
    for n, (w, g) in total.items(): print(f'{n}: overall {w / g:.0%} vs the other decks')
