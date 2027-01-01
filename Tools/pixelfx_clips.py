# pixelfx_build.py 의 설정: 어느 그림의 몇 번째 프레임들을 어떻게 깎을지.
#   frames: 쓸 프레임 번호 / k: 화소 k x k 를 한 칸으로 / keep: 이웃이 이보다 적은 잔 조각은 지운다
#   a, l: 이 값보다 투명하거나 어두운 화소(빛 번짐)는 버린다 / cells: 이미 굵은 픽셀인 그림의 한 칸 화소 수
#   TINTS 는 미리보기에만 쓰는 색이다 (게임에서는 부를 때 색을 입힌다)
CLIPS = [
    # pixelfx.io (MIT)
    dict(name='slash',  src='pixelfx/melee_sword-slash',   frames=[1, 3, 4, 5, 6, 7], k=3, keep=2),
    dict(name='cross',  src='pixelfx/melee_double-slash',  frames=[5, 7, 9, 11, 13], k=3, keep=2),
    dict(name='claw',   src='pixelfx/melee_claw-swipe',    frames=[5, 7, 9, 11, 13], k=3, keep=1),
    dict(name='thrust', src='pixelfx/melee_thrust',        frames=[3, 5, 7, 9, 11], k=3, keep=2),
    dict(name='spark',  src='pixelfx/impacts_blunt-hit',   frames=[0, 2, 4, 6, 8], k=3, keep=1),
    dict(name='parry',  src='pixelfx/impacts_parry',       frames=[0, 2, 4, 6, 8, 11], k=4, keep=1),
    dict(name='guard',  src='pixelfx/impacts_shield-block', frames=[0, 3, 6, 10, 15, 20, 24], k=3, keep=1),
    dict(name='poof',   src='pixelfx/spawn_poof',          frames=[2, 5, 9, 14, 20, 26, 32], k=4, keep=1),
    dict(name='pickup', src='pixelfx/pickups_collect-burst', frames=[0, 3, 6, 10, 14, 18], k=4, keep=0),
    dict(name='land',   src='pixelfx/impacts_heavy-landing', frames=[3, 6, 9, 12, 15, 18], k=3, keep=1, l=0.2, a=90),
    # 00gamedevs.com (2D Atlas, 굵은 픽셀로 내보낸 것)
    dict(name='burst',   src='00gd/fire-explosion_8x1_64',      grid=(8, 1), cells=21, frames=[0, 1, 2, 3, 4], l=0.16, levels=[(0.8, 255), (0.45, 178), (0.0, 110)]),
    dict(name='sparkle', src='00gd/healing-field_top_8x1_64',   grid=(8, 1), cells=21, frames=[1, 2, 3, 4, 6, 7], l=0.2),
    dict(name='bolt',    src='00gd/thunder-strike_side_8x1_64', grid=(8, 1), cells=21, frames=[0, 1, 2, 3, 4, 5], l=0.05, levels=[(0.6, 255), (0.25, 178), (0.0, 110)]),
    dict(name='dust',    src='00gd/shockwave_top_8x1_64',       grid=(8, 1), cells=21, frames=[0, 1, 2, 3], l=0.1, flat=True),
]
TINTS = dict(slash=(255, 214, 60), cross=(255, 70, 60), claw=(255, 60, 70), thrust=(110, 230, 255), spark=(255, 255, 255),
             parry=(110, 230, 255), guard=(100, 150, 255), poof=(255, 255, 255), pickup=(255, 214, 60), land=(255, 255, 255),
             burst=(255, 120, 40), sparkle=(100, 255, 130), bolt=(255, 214, 60), dust=(220, 220, 220))
