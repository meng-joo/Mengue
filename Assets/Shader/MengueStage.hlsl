// 전투 무대의 어둠: 싸우는 자리에서 멀어질수록 검게 사라진다. (값은 전투 중에만 BattleStage.cs 가 넣는다. 평소에는 모두 0 이라 아무 일도 하지 않는다)
#ifndef MENGUE_STAGE_INCLUDED
#define MENGUE_STAGE_INCLUDED

float4 _MengueStage;        // xy: 무대의 가운데 (월드의 x, z),  z: 어두워지기 시작하는 거리,  w: 완전히 검어지는 거리 (0 이면 끈다)
float4 _MengueStageView;    // xy: 카메라가 보는 쪽 (바닥에 눕힌 방향),  z: 무대보다 카메라에 가까운 쪽의 거리를 얼마로 칠지 (1 이면 그대로)

// 1 이면 그대로, 0 이면 완전히 어둡다
half MengueStageFade(float3 positionWS)
{
    if (_MengueStage.w <= 0.0) return 1.0;

    float2 offset = positionWS.xz - _MengueStage.xy;
    float along = dot(offset, _MengueStageView.xy);
    offset -= _MengueStageView.xy * (min(along, 0.0) * (1.0 - _MengueStageView.z));      // 카메라 앞의 바닥은 덜 어둡게

    return 1.0 - smoothstep(_MengueStage.z, _MengueStage.w, length(offset));
}

#endif
