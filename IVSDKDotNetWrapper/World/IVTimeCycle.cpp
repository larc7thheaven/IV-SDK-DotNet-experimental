#include "pch.h"
#include "IVTimeCycle.h"

// Every parameter of eTimeCycleParam with the field it stands for and the type of that field
#define TIME_CYCLE_PARAMETERS(asFloat, asInt, asUInt, asVector) \
    asUInt(Ambient0Color, mAmbient0Color) \
    asUInt(Ambient1Color, mAmbient1Color) \
    asUInt(DirLightColor, mDirLightColor) \
    asFloat(DirLightMultiplier, mDirLightMultiplier) \
    asFloat(Ambient0Multiplier, mAmbient0Multiplier) \
    asFloat(Ambient1Multiplier, mAmbient1Multiplier) \
    asFloat(AOStrength, mAOStrength) \
    asFloat(PedAOStrength, mPedAOStrength) \
    asFloat(RimLightingMultiplier, mRimLightingMultiplier) \
    asFloat(SkyLightMultiplier, mSkyLightMultiplier) \
    asFloat(DirLightSpecMultiplier, mDirLightSpecMultiplier) \
    asUInt(SkyBottomColorFogDensity, mSkyBottomColorFogDensity) \
    asUInt(SunCore, mSunCore) \
    asFloat(CoronaBrightness, mCoronaBrightness) \
    asFloat(CoronaSize, mCoronaSize) \
    asFloat(DistantCoronaBrightness, mDistantCoronaBrightness) \
    asFloat(DistantCoronaSize, mDistantCoronaSize) \
    asFloat(FarClip, mFarClip) \
    asFloat(FogStart, mFogStart) \
    asFloat(DOFStart, mDOFStart) \
    asFloat(NearDOFBlur, mNearDOFBlur) \
    asFloat(FarDOFBlur, mFarDOFBlur) \
    asUInt(LowCloudsColor, mLowCloudsColor) \
    asUInt(BottomCloudsColor, mBottomCloudsColor) \
    asUInt(Water, mWater) \
    asFloat(WaterReflectionMultiplier, mWaterReflectionMultiplier) \
    asFloat(ParticleBrightness, mParticleBrightness) \
    asFloat(Exposure, mExposure) \
    asFloat(BloomThreshold, mBloomThreshold) \
    asFloat(MidGrayValue, mMidGrayValue) \
    asFloat(BloomIntensity, mBloomIntensity) \
    asUInt(ColorCorrection, mColorCorrection) \
    asUInt(ColorAdd, mColorAdd) \
    asFloat(Desaturation, mDesaturation) \
    asFloat(Contrast, mContrast) \
    asFloat(Gamma, mGamma) \
    asFloat(DesaturationFar, mDesaturationFar) \
    asFloat(ContrastFar, mContrastFar) \
    asFloat(GammaFar, mGammaFar) \
    asFloat(DepthFxNear, mDepthFxNear) \
    asFloat(DepthFxFar, mDepthFxFar) \
    asFloat(LumMin, mLumMin) \
    asFloat(LumMax, mLumMax) \
    asFloat(LumDelay, mLumDelay) \
    asInt(CloudAlpha, mCloudAlpha) \
    asFloat(UnusedD0, mUnusedD0) \
    asFloat(Temperature, mTemperature) \
    asFloat(GlobalReflectionMultiplier, mGlobalReflectionMultiplier) \
    asFloat(UnusedDC, mUnusedDC) \
    asVector(SkyColor, mSkyColor) \
    asFloat(UnusedEC, mUnusedEC) \
    asVector(SkyHorizonColor, mSkyHorizonColor) \
    asFloat(UnusedFC, mUnusedFC) \
    asVector(SkyEastHorizonColor, mSkyEastHorizonColor) \
    asFloat(Unused10C, mUnused10C) \
    asVector(Cloud1Color, mCloud1Color) \
    asFloat(Unknown11C, mUnknown11C) \
    asFloat(SkyHorizonHeight, mSkyHorizonHeight) \
    asFloat(SkyHorizonBrightness, mSkyHorizonBrightness) \
    asFloat(SunAxisX, mSunAxisX) \
    asFloat(SunAxisY, mSunAxisY) \
    asVector(Cloud2Color, mCloud2Color) \
    asFloat(Unused13C, mUnused13C) \
    asFloat(Cloud2ShadowStrength, mCloud2ShadowStrength) \
    asFloat(Cloud2Threshold, mCloud2Threshold) \
    asFloat(Cloud2Bias1, mCloud2Bias1) \
    asFloat(Cloud2Scale, mCloud2Scale) \
    asFloat(CloudInScatteringRange, mCloudInScatteringRange) \
    asFloat(Cloud2Bias2, mCloud2Bias2) \
    asFloat(DetailNoiseScale, mDetailNoiseScale) \
    asFloat(DetailNoiseMultiplier, mDetailNoiseMultiplier) \
    asFloat(Cloud2Offset, mCloud2Offset) \
    asFloat(CloudWarp, mCloudWarp) \
    asFloat(CloudsFadeOut, mCloudsFadeOut) \
    asFloat(Cloud1Bias, mCloud1Bias) \
    asFloat(Cloud1Detail, mCloud1Detail) \
    asFloat(Cloud1Threshold, mCloud1Threshold) \
    asFloat(Cloud1Height, mCloud1Height) \
    asFloat(Unused17C, mUnused17C) \
    asVector(Cloud3Color, mCloud3Color) \
    asFloat(Unused18C, mUnused18C) \
    asFloat(Unknown190, mUnknown190) \
    asVector(SunColor, mSunColor) \
    asFloat(Unused1AC, mUnused1AC) \
    asFloat(CloudsBrightness, mCloudsBrightness) \
    asFloat(DetailNoiseOffset, mDetailNoiseOffset) \
    asFloat(StarsBrightness, mStarsBrightness) \
    asFloat(VisibleStars, mVisibleStars) \
    asFloat(MoonBrightness, mMoonBrightness) \
    asVector(MoonColor, mMoonColor) \
    asFloat(Unused1DC, mUnused1DC) \
    asFloat(MoonGlow, mMoonGlow) \
    asFloat(MoonParam3, mMoonParam3) \
    asFloat(SunCenterStart, SunCenterStart) \
    asFloat(SunCenterEnd, SunCenterEnd) \
    asFloat(SunSize, mSunSize) \
    asFloat(Unknown200, mUnknown200) \
    asFloat(SkyBrightness, mSkyBrightness) \
    asFloat(Unused208, mUnused208) \
    asInt(FilmGrain, mFilmGrain)

namespace IVSDKDotNet
{

    // - - - Constructor - - -
    IVTimeCycleParams::IVTimeCycleParams(TimeCycleParams* nativePtr)
    {
        NativeTimeCycleParams = nativePtr;
    }
    IVTimeCycle::IVTimeCycle(CTimeCycle* nativePtr)
    {
        NativeTimeCycle = nativePtr;
    }

    // The parameters of one of the 11 time slots and 9 weathers, or nullptr when there is no such slot or weather
    static TimeCycleParams* FindParams(CTimeCycle* timeCycle, int32_t timeIndex, int32_t weather)
    {
        if (!timeCycle || timeIndex < 0 || timeIndex >= 11 || weather < 0 || weather >= 9)
            return nullptr;

        return &timeCycle->mParams[timeIndex][weather];
    }
    static TimeCycleParams* FindParamsOfHour(CTimeCycle* timeCycle, int32_t gameHour, int32_t weather)
    {
        const int32_t gameTimeToTimecycTimeIndex[24] = { 0, 0, 0, 0, 0, 1, 2, 3, 3, 4, 4, 4, 5, 5, 5, 5, 5, 5, 6, 7, 8, 9, 10, 10 };

        if (gameHour < 0 || gameHour > 23)
            return nullptr;

        return FindParams(timeCycle, gameTimeToTimecycTimeIndex[gameHour], weather);
    }

    // - - - Methods / Functions - - -
    IVTimeCycleParams^ IVTimeCycle::GetTimeCycleParamsByIndex(int32_t timeIndex, int32_t weather)
    {
        TimeCycleParams* params = FindParams(NativeTimeCycle, timeIndex, weather);
        return params ? gcnew IVTimeCycleParams(params) : nullptr;
    }
    IVTimeCycleParams^ IVTimeCycle::GetTimeCycleParams(int32_t gameHour, int32_t weather)
    {
        TimeCycleParams* params = FindParamsOfHour(NativeTimeCycle, gameHour, weather);
        return params ? gcnew IVTimeCycleParams(params) : nullptr;
    }

    generic <typename T>
    T IVTimeCycle::GetSingleTimeCycleParameter(int32_t gameHour, int32_t weather, eTimeCycleParam param)
    {
        TimeCycleParams* params = FindParamsOfHour(NativeTimeCycle, gameHour, weather);

        if (!params)
            return T();

        System::Object^ value = nullptr;

#define READ_FIELD(name, field) case eTimeCycleParam::name: value = params->field; break;
#define READ_VECTOR(name, field) case eTimeCycleParam::name: value = CVectorToVector3(params->field); break;
        switch (param)
        {
            TIME_CYCLE_PARAMETERS(READ_FIELD, READ_FIELD, READ_FIELD, READ_VECTOR)
        }
#undef READ_FIELD
#undef READ_VECTOR

        return safe_cast<T>(value);
    }

    generic <typename T>
    bool IVTimeCycle::SetSingleTimeCycleParameter(int32_t gameHour, int32_t weather, eTimeCycleParam param, T value)
    {
        TimeCycleParams* params = FindParamsOfHour(NativeTimeCycle, gameHour, weather);

        if (!params)
            return false;

#define WRITE_FLOAT(name, field) case eTimeCycleParam::name: params->field = Convert::ToSingle(value); break;
#define WRITE_INT(name, field) case eTimeCycleParam::name: params->field = Convert::ToInt32(value); break;
#define WRITE_UINT(name, field) case eTimeCycleParam::name: params->field = Convert::ToUInt32(value); break;
#define WRITE_VECTOR(name, field) case eTimeCycleParam::name: params->field = Vector3ToCVector(safe_cast<Vector3>(value)); break;
        switch (param)
        {
            TIME_CYCLE_PARAMETERS(WRITE_FLOAT, WRITE_INT, WRITE_UINT, WRITE_VECTOR)
        }
#undef WRITE_FLOAT
#undef WRITE_INT
#undef WRITE_UINT
#undef WRITE_VECTOR

        return true;
    }

    void IVTimeCycle::Initialise()
    {
        if (CLR::CLRBridge::IsShuttingDown)
            return;

        CTimeCycle::Initialise();
    }
    void IVTimeCycle::InitModifiers()
    {
        if (CLR::CLRBridge::IsShuttingDown)
            return;

        CTimeCycle::InitModifiers();
    }

}