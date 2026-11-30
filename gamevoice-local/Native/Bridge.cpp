// SPDX-License-Identifier: GPL-3.0-only
#include <tesseract/capi.h>
#include <cstring>

#define EXPORT extern "C" __declspec(dllexport)

EXPORT TessBaseAPI* gv_create(const char* model, int size) noexcept
{
    if (!model || size != 4113088) return nullptr;
    TessBaseAPI* engine = nullptr;
    try {
        engine = TessBaseAPICreate();
        if (engine && TessBaseAPIInit5(engine, model, size, "eng", tesseract::OEM_LSTM_ONLY,
                                      nullptr, 0, nullptr, nullptr, 0, 0) == 0) {
            TessBaseAPISetPageSegMode(engine, tesseract::PSM_SINGLE_BLOCK);
            return engine;
        }
    } catch (...) {
        // A C++ exception must not cross the C ABI.
    }
    if (engine) TessBaseAPIDelete(engine);
    return nullptr;
}

EXPORT int gv_read(TessBaseAPI* engine, const unsigned char* pixels,
                  int width, int height, char* output, int capacity) noexcept
{
    if (!engine || !pixels || !output || capacity < 2 ||
        width < 2 || height < 2 || width > 4096 || height > 4096 ||
        static_cast<long long>(width) * height > 2'100'000) return -1;

    char* text = nullptr;
    try {
        TessBaseAPISetImage(engine, pixels, width, height, 1, width);
        TessBaseAPISetSourceResolution(engine, 150);
        text = TessBaseAPIGetUTF8Text(engine);
        if (!text) {
            TessBaseAPIClear(engine);
            return -1;
        }
        const auto size = std::strlen(text);
        const auto result = size < static_cast<size_t>(capacity) ? static_cast<int>(size) : 0;
        if (result) std::memcpy(output, text, static_cast<size_t>(result));
        output[result] = '\0';
        TessDeleteText(text);
        text = nullptr;
        TessBaseAPIClear(engine);
        return result;
    } catch (...) {
        if (text) TessDeleteText(text);
        return -1;
    }
}

EXPORT void gv_close(TessBaseAPI* engine) noexcept
{
    if (engine) TessBaseAPIDelete(engine);
}
