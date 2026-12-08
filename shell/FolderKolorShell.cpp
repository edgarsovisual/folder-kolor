// Folder Kolor - extensión del menú contextual moderno de Windows 11 (IExplorerCommand).
// Muestra "Color de carpeta" con un submenú de prioridades. Al elegir una, lanza
// FolderKolor.exe (vía su alias de ejecución, para que corra con la identidad del paquete),
// que es quien escribe el desktop.ini. Así la lógica de color vive en un solo lugar.
//
// Los textos del menú deben coincidir con src/Palette.cs.

#include <windows.h>
#include <shlobj.h>
#include <shobjidl.h>
#include <shlwapi.h>
#include <new>
#include <string>
#include <vector>

// {5B75BEA6-3DA6-4CA5-B4F0-31556EBF7874} — también en packaging/AppxManifest.xml
static const CLSID CLSID_FolderKolorMenu =
    { 0x5b75bea6, 0x3da6, 0x4ca5, { 0xb4, 0xf0, 0x31, 0x55, 0x6e, 0xbf, 0x78, 0x74 } };

static HMODULE g_module = nullptr;
static long g_objects = 0;

struct MenuEntry { const wchar_t* id; const wchar_t* title; bool icon; bool separatorBefore; };

static const MenuEntry kEntries[] = {
    { L"rojo",     L"Urgente (rojo)",              true,  false },
    { L"naranja",  L"Alta (naranja)",              true,  false },
    { L"amarillo", L"Media (amarillo)",            true,  false },
    { L"verde",    L"Baja (verde)",                true,  false },
    { L"azul",     L"Informaci\u00F3n (azul)",     true,  false },
    { L"morado",   L"Ideas (morado)",              true,  false },
    { L"gris",     L"En pausa (gris)",             true,  false },
    { L"quitar",   L"Quitar color",                false, true  },
};
static const ULONG kEntryCount = ARRAYSIZE(kEntries);

// ---------------------------------------------------------------- utilidades

static std::wstring ModuleDir()
{
    wchar_t buf[MAX_PATH * 2];
    DWORD n = GetModuleFileNameW(g_module, buf, ARRAYSIZE(buf));
    std::wstring s(buf, n);
    size_t p = s.find_last_of(L'\\');
    return p == std::wstring::npos ? s : s.substr(0, p);
}

static std::wstring ExePath()
{
    // El alias da al proceso la identidad del paquete (rutas de datos estables).
    wchar_t local[MAX_PATH];
    DWORD n = GetEnvironmentVariableW(L"LOCALAPPDATA", local, ARRAYSIZE(local));
    if (n > 0 && n < ARRAYSIZE(local))
    {
        std::wstring alias = std::wstring(local) + L"\\Microsoft\\WindowsApps\\folderkolor.exe";
        if (GetFileAttributesW(alias.c_str()) != INVALID_FILE_ATTRIBUTES)
            return alias;
    }
    return ModuleDir() + L"\\FolderKolor.exe";
}

static HRESULT RunColor(const wchar_t* colorId, IShellItemArray* items)
{
    if (!items) return E_INVALIDARG;
    DWORD count = 0;
    HRESULT hr = items->GetCount(&count);
    if (FAILED(hr)) return hr;

    std::wstring cmd = L"\"" + ExePath() + L"\" --color " + colorId;
    DWORD added = 0;
    for (DWORD i = 0; i < count; i++)
    {
        IShellItem* item = nullptr;
        if (FAILED(items->GetItemAt(i, &item))) continue;
        PWSTR path = nullptr;
        if (SUCCEEDED(item->GetDisplayName(SIGDN_FILESYSPATH, &path)))
        {
            std::wstring p(path);
            CoTaskMemFree(path);
            // "C:\" entre comillas rompería la línea de comandos: quitar la barra final.
            while (!p.empty() && p.back() == L'\\') p.pop_back();
            if (!p.empty()) { cmd += L" \"" + p + L"\""; added++; }
        }
        item->Release();
    }
    if (added == 0) return S_OK;

    std::vector<wchar_t> buf(cmd.begin(), cmd.end());
    buf.push_back(L'\0');
    STARTUPINFOW si = {};
    si.cb = sizeof(si);
    PROCESS_INFORMATION pi = {};
    if (!CreateProcessW(nullptr, buf.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &si, &pi))
        return HRESULT_FROM_WIN32(GetLastError());
    AllowSetForegroundWindow(pi.dwProcessId); // por si necesita mostrar un error
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    return S_OK;
}

// ---------------------------------------------------------------- base COM

class ComObject
{
protected:
    long m_ref = 1;
    ComObject() { InterlockedIncrement(&g_objects); }
    virtual ~ComObject() { InterlockedDecrement(&g_objects); }
};

#define FK_REFCOUNT                                                                  \
    IFACEMETHODIMP_(ULONG) AddRef() override { return InterlockedIncrement(&m_ref); } \
    IFACEMETHODIMP_(ULONG) Release() override                                        \
    {                                                                                \
        long r = InterlockedDecrement(&m_ref);                                       \
        if (r == 0) delete this;                                                     \
        return r;                                                                    \
    }

// ---------------------------------------------------------------- subcomando (un color)

class ColorCommand final : public IExplorerCommand, ComObject
{
    const MenuEntry& m_entry;
public:
    explicit ColorCommand(const MenuEntry& e) : m_entry(e) {}
    FK_REFCOUNT

    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IExplorerCommand)
        {
            *ppv = static_cast<IExplorerCommand*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }

    IFACEMETHODIMP GetTitle(IShellItemArray*, LPWSTR* name) override { return SHStrDupW(m_entry.title, name); }

    IFACEMETHODIMP GetIcon(IShellItemArray*, LPWSTR* icon) override
    {
        *icon = nullptr;
        if (!m_entry.icon) return E_NOTIMPL;
        std::wstring path = ModuleDir() + L"\\icons\\" + m_entry.id + L".ico,0";
        return SHStrDupW(path.c_str(), icon);
    }

    IFACEMETHODIMP GetToolTip(IShellItemArray*, LPWSTR* tip) override { *tip = nullptr; return E_NOTIMPL; }
    IFACEMETHODIMP GetCanonicalName(GUID* guid) override { *guid = GUID_NULL; return E_NOTIMPL; }
    IFACEMETHODIMP GetState(IShellItemArray*, BOOL, EXPCMDSTATE* state) override { *state = ECS_ENABLED; return S_OK; }
    IFACEMETHODIMP Invoke(IShellItemArray* items, IBindCtx*) override { return RunColor(m_entry.id, items); }
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* flags) override
    {
        *flags = m_entry.separatorBefore ? ECF_SEPARATORBEFORE : ECF_DEFAULT;
        return S_OK;
    }
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** e) override { *e = nullptr; return E_NOTIMPL; }
};

// ---------------------------------------------------------------- enumerador del submenú

class ColorEnum final : public IEnumExplorerCommand, ComObject
{
    ULONG m_pos = 0;
public:
    FK_REFCOUNT

    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IEnumExplorerCommand)
        {
            *ppv = static_cast<IEnumExplorerCommand*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }

    IFACEMETHODIMP Next(ULONG celt, IExplorerCommand** out, ULONG* fetched) override
    {
        if (!out) return E_POINTER;
        ULONG n = 0;
        while (n < celt && m_pos < kEntryCount)
        {
            ColorCommand* c = new (std::nothrow) ColorCommand(kEntries[m_pos]);
            if (!c) break;
            out[n++] = c;
            m_pos++;
        }
        if (fetched) *fetched = n;
        return n == celt ? S_OK : S_FALSE;
    }

    IFACEMETHODIMP Skip(ULONG celt) override
    {
        m_pos = (m_pos + celt > kEntryCount) ? kEntryCount : m_pos + celt;
        return m_pos < kEntryCount ? S_OK : S_FALSE;
    }

    IFACEMETHODIMP Reset() override { m_pos = 0; return S_OK; }

    IFACEMETHODIMP Clone(IEnumExplorerCommand** e) override
    {
        ColorEnum* c = new (std::nothrow) ColorEnum();
        if (!c) return E_OUTOFMEMORY;
        c->m_pos = m_pos;
        *e = c;
        return S_OK;
    }
};

// ---------------------------------------------------------------- comando raíz "Color de carpeta"

class RootCommand final : public IExplorerCommand, ComObject
{
public:
    FK_REFCOUNT

    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IExplorerCommand)
        {
            *ppv = static_cast<IExplorerCommand*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }

    IFACEMETHODIMP GetTitle(IShellItemArray*, LPWSTR* name) override { return SHStrDupW(L"Color de carpeta", name); }

    IFACEMETHODIMP GetIcon(IShellItemArray*, LPWSTR* icon) override
    {
        std::wstring path = ModuleDir() + L"\\icons\\app.ico,0";
        return SHStrDupW(path.c_str(), icon);
    }

    IFACEMETHODIMP GetToolTip(IShellItemArray*, LPWSTR* tip) override { *tip = nullptr; return E_NOTIMPL; }
    IFACEMETHODIMP GetCanonicalName(GUID* guid) override { *guid = CLSID_FolderKolorMenu; return S_OK; }

    IFACEMETHODIMP GetState(IShellItemArray* items, BOOL, EXPCMDSTATE* state) override
    {
        // Ocultarlo si la selección no tiene carpetas reales del disco (p. ej. "Este equipo").
        *state = ECS_HIDDEN;
        DWORD count = 0;
        if (items && SUCCEEDED(items->GetCount(&count)) && count > 0)
        {
            SFGAOF attrs = 0;
            if (SUCCEEDED(items->GetAttributes(SIATTRIBFLAGS_AND, SFGAO_FILESYSTEM | SFGAO_FOLDER, &attrs)) &&
                (attrs & (SFGAO_FILESYSTEM | SFGAO_FOLDER)) == (SFGAO_FILESYSTEM | SFGAO_FOLDER))
                *state = ECS_ENABLED;
        }
        return S_OK;
    }

    IFACEMETHODIMP Invoke(IShellItemArray*, IBindCtx*) override { return E_NOTIMPL; }
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* flags) override { *flags = ECF_HASSUBCOMMANDS; return S_OK; }

    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** e) override
    {
        ColorEnum* c = new (std::nothrow) ColorEnum();
        if (!c) return E_OUTOFMEMORY;
        *e = c;
        return S_OK;
    }
};

// ---------------------------------------------------------------- fábrica y exportaciones

class Factory final : public IClassFactory, ComObject
{
public:
    FK_REFCOUNT

    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IClassFactory)
        {
            *ppv = static_cast<IClassFactory*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }

    IFACEMETHODIMP CreateInstance(IUnknown* outer, REFIID riid, void** ppv) override
    {
        *ppv = nullptr;
        if (outer) return CLASS_E_NOAGGREGATION;
        RootCommand* cmd = new (std::nothrow) RootCommand();
        if (!cmd) return E_OUTOFMEMORY;
        HRESULT hr = cmd->QueryInterface(riid, ppv);
        cmd->Release();
        return hr;
    }

    IFACEMETHODIMP LockServer(BOOL lock) override
    {
        if (lock) InterlockedIncrement(&g_objects); else InterlockedDecrement(&g_objects);
        return S_OK;
    }
};

STDAPI DllGetClassObject(REFCLSID clsid, REFIID riid, void** ppv)
{
    if (!ppv) return E_POINTER;
    *ppv = nullptr;
    if (clsid != CLSID_FolderKolorMenu) return CLASS_E_CLASSNOTAVAILABLE;
    Factory* f = new (std::nothrow) Factory();
    if (!f) return E_OUTOFMEMORY;
    HRESULT hr = f->QueryInterface(riid, ppv);
    f->Release();
    return hr;
}

STDAPI DllCanUnloadNow()
{
    return g_objects == 0 ? S_OK : S_FALSE;
}

BOOL APIENTRY DllMain(HMODULE module, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
    {
        g_module = module;
        DisableThreadLibraryCalls(module);
    }
    return TRUE;
}
