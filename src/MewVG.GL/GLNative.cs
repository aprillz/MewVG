using System.Text;
using System.Runtime.InteropServices;

namespace Aprillz.MewVG;

internal enum EnableCap : int
{
    Blend = 0x0BE2,
    CullFace = 0x0B44,
    DepthTest = 0x0B71,
    ScissorTest = 0x0C11
}

internal enum CullFaceMode : int
{
    Back = 0x0405
}

internal enum FrontFaceDirection : int
{
    Ccw = 0x0901
}

internal enum TextureUnit : int
{
    Texture0 = 0x84C0,
    Texture1 = 0x84C1,
    Texture2 = 0x84C2,
}

internal enum TextureTarget : int
{
    Texture2D = 0x0DE1
}

internal enum BufferTarget : int
{
    ArrayBuffer = 0x8892,
    ElementArrayBuffer = 0x8893,
}

internal enum BufferUsageHint : int
{
    StreamDraw = 0x88E0,
    StaticDraw = 0x88E4,
}

internal enum VertexAttribPointerType : int
{
    Float = 0x1406
}

internal enum PixelStoreParameter : int
{
    UnpackAlignment = 0x0CF5,
    UnpackRowLength = 0x0CF2,
    UnpackSkipPixels = 0x0CF4,
    UnpackSkipRows = 0x0CF3
}

internal enum PixelInternalFormat : int
{
    Rgba = 0x1908,
    R8 = 0x8229
}

internal enum PixelFormat : int
{
    Rgba = 0x1908,
    Red = 0x1903,
    // GL_BGRA - desktop GL ≥ 1.2 (and macOS GL3.2). Combined with PixelType.UnsignedInt_8_8_8_8_Rev
    // this matches the BGRA byte layout used by Direct2D / GDI / WIC sources, so the upload
    // is a straight DMA with no CPU swap.
    Bgra = 0x80E1,
}

internal enum PixelType : int
{
    UnsignedByte = 0x1401,
    // 32-bit packed reverse - interprets each 4-byte unit as little-endian, so the source
    // byte order BGRA in memory becomes the texel components R=B, G=G, B=R, A=A. Pair with
    // PixelFormat.Bgra; the texture's internal format stays GL_RGBA8 and shaders sample
    // `.rgba` to get (R, G, B, A) correctly.
    UnsignedInt_8_8_8_8_Rev = 0x8367,
}

internal enum TextureMinFilter : int
{
    NearestMipmapNearest = 0x2700,
    LinearMipmapLinear = 0x2703,
    Nearest = 0x2600,
    Linear = 0x2601
}

internal enum TextureMagFilter : int
{
    Nearest = 0x2600,
    Linear = 0x2601
}

internal enum TextureParameterName : int
{
    TextureMinFilter = 0x2801,
    TextureMagFilter = 0x2800,
    TextureWrapS = 0x2802,
    TextureWrapT = 0x2803
}

internal enum TextureWrapMode : int
{
    ClampToEdge = 0x812F,
    Repeat = 0x2901
}

internal enum GenerateMipmapTarget : int
{
    Texture2D = 0x0DE1
}

internal enum FramebufferTarget : int
{
    Framebuffer = 0x8D40
}

internal enum FramebufferAttachment : int
{
    ColorAttachment0 = 0x8CE0
}

internal enum FramebufferErrorCode : int
{
    FramebufferComplete = 0x8CD5
}

internal enum PrimitiveType : int
{
    TriangleFan = 0x0006,
    TriangleStrip = 0x0005,
    Triangles = 0x0004
}

internal enum BlendingFactorSrc : int
{
    Zero = 0,
    One = 1,
    SrcColor = 0x0300,
    OneMinusSrcColor = 0x0301,
    DstColor = 0x0306,
    OneMinusDstColor = 0x0307,
    SrcAlpha = 0x0302,
    OneMinusSrcAlpha = 0x0303,
    DstAlpha = 0x0304,
    OneMinusDstAlpha = 0x0305,
    SrcAlphaSaturate = 0x0308
}

internal enum BlendingFactorDest : int
{
    Zero = 0,
    One = 1,
    SrcColor = 0x0300,
    OneMinusSrcColor = 0x0301,
    DstColor = 0x0306,
    OneMinusDstColor = 0x0307,
    SrcAlpha = 0x0302,
    OneMinusSrcAlpha = 0x0303,
    DstAlpha = 0x0304,
    OneMinusDstAlpha = 0x0305,
    SrcAlphaSaturate = 0x0308
}

internal enum ShaderType : int
{
    VertexShader = 0x8B31,
    FragmentShader = 0x8B30
}

internal enum ShaderParameter : int
{
    CompileStatus = 0x8B81
}

internal enum GetProgramParameterName : int
{
    LinkStatus = 0x8B82
}

internal enum GetPName : int
{
    MaxTextureSize = 0x0D33,
    Viewport = 0x0BA2,
    MaxRenderbufferSize = 0x84E8,
    FramebufferBinding = 0x8CA6
}

internal enum BlendEquationMode : int
{
    FuncAdd = 0x8006,
    Max = 0x8008
}

[Flags]
internal enum ClearBufferMask : uint
{
    ColorBufferBit = 0x00004000
}

internal enum All : int
{
    True = 1
}

internal static unsafe class GL
{
    private const uint GL_RENDERER = 0x1F01;
    private const uint GL_SYNC_GPU_COMMANDS_COMPLETE = 0x9117;
    private const uint GL_SYNC_STATUS = 0x9114;
    private const int GL_SIGNALED = 0x9119;
    private static bool _initialized;
    private static MewVGGLProfile _profile;
    private static Func<string, nint>? _getProcAddress;

    public static MewVGGLProfile Profile => _profile;

    // Capability view of the profile: call sites branch on what a surface can do, not on which
    // surface it is, so adding a profile only touches the derivations here.

    /// <summary>Whether GL_BGRA + UNSIGNED_INT_8_8_8_8_REV upload is available (GLES3/WebGL2 has neither).</summary>
    public static bool SupportsBgraUpload => _profile == MewVGGLProfile.Gl3Core;

    private static delegate* unmanaged<uint, void> _glUseProgram;
    private static delegate* unmanaged<uint, void> _glEnable;
    private static delegate* unmanaged<uint, void> _glDisable;
    private static delegate* unmanaged<uint, void> _glCullFace;
    private static delegate* unmanaged<uint, void> _glFrontFace;
    private static delegate* unmanaged<byte, byte, byte, byte, void> _glColorMask;
    private static delegate* unmanaged<uint, void> _glActiveTexture;
    private static delegate* unmanaged<uint, uint, void> _glBindTexture;
    private static delegate* unmanaged<uint, void> _glBindVertexArray;
    private static delegate* unmanaged<uint, uint, void> _glBindBuffer;
    private static delegate* unmanaged<uint, nint, void*, uint, void> _glBufferData;
    private static delegate* unmanaged<uint, nint, nint, void*, void> _glBufferSubData;
    // Optional: GL 3.2, GLES3 and WebGL2 have sync objects; null on a context without them.
    private static delegate* unmanaged<uint, uint, void*> _glFenceSync;
    private static delegate* unmanaged<void*, void> _glDeleteSync;
    private static delegate* unmanaged<void*, uint, int, int*, int*, void> _glGetSynciv;
    private static delegate* unmanaged<uint, void> _glEnableVertexAttribArray;
    private static delegate* unmanaged<uint, void> _glDisableVertexAttribArray;
    private static delegate* unmanaged<uint, int, uint, byte, int, void*, void> _glVertexAttribPointer;
    private static delegate* unmanaged<uint, float, float, float, float, void> _glVertexAttrib4f;
    private static delegate* unmanaged<int, int, void> _glUniform1i;
    private static delegate* unmanaged<int, float, void> _glUniform1f;
    private static delegate* unmanaged<int, int, float*, void> _glUniform2fv;
    private static delegate* unmanaged<int, int, float*, void> _glUniform4fv;
    private static delegate* unmanaged<int, uint*, void> _glGenTextures;
    private static delegate* unmanaged<int, uint*, void> _glDeleteTextures;
    private static delegate* unmanaged<uint, int, void> _glPixelStorei;
    private static delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void> _glTexImage2D;
    private static delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void> _glTexSubImage2D;
    private static delegate* unmanaged<uint, uint, int, void> _glTexParameteri;
    private static delegate* unmanaged<uint, void> _glGenerateMipmap;
    private static delegate* unmanaged<uint, int, int, void> _glDrawArrays;
    private static delegate* unmanaged<uint, int, int, int, void> _glDrawArraysInstanced;
    private static delegate* unmanaged<uint, int, uint, void*, int, void> _glDrawElementsInstanced;
    private static delegate* unmanaged<uint, uint, void> _glVertexAttribDivisor;
    private static delegate* unmanaged<uint, uint, uint, uint, void> _glBlendFuncSeparate;
    private static delegate* unmanaged<uint, uint> _glCreateShader;
    private static delegate* unmanaged<uint, int, byte**, int*, void> _glShaderSource;
    private static delegate* unmanaged<uint, void> _glCompileShader;
    private static delegate* unmanaged<uint, uint, int*, void> _glGetShaderiv;
    private static delegate* unmanaged<uint, int, int*, byte*, void> _glGetShaderInfoLog;
    private static delegate* unmanaged<uint> _glCreateProgram;
    private static delegate* unmanaged<uint, uint, void> _glAttachShader;
    private static delegate* unmanaged<uint, uint, byte*, void> _glBindAttribLocation;
    private static delegate* unmanaged<uint, void> _glLinkProgram;
    private static delegate* unmanaged<uint, uint, int*, void> _glGetProgramiv;
    private static delegate* unmanaged<uint, int, int*, byte*, void> _glGetProgramInfoLog;
    private static delegate* unmanaged<uint, byte*, int> _glGetUniformLocation;
    private static delegate* unmanaged<uint, void> _glDeleteProgram;
    private static delegate* unmanaged<uint, void> _glDeleteShader;
    private static delegate* unmanaged<int, uint*, void> _glGenVertexArrays;
    private static delegate* unmanaged<int, uint*, void> _glGenBuffers;
    private static delegate* unmanaged<int, uint*, void> _glDeleteBuffers;
    private static delegate* unmanaged<int, uint*, void> _glDeleteVertexArrays;
    private static delegate* unmanaged<uint, int*, void> _glGetIntegerv;
    private static delegate* unmanaged<uint, byte*> _glGetString;
    private static delegate* unmanaged<uint> _glGetError;
    private static delegate* unmanaged<int, uint*, void> _glGenFramebuffers;
    private static delegate* unmanaged<uint, uint, void> _glBindFramebuffer;
    private static delegate* unmanaged<uint, uint, uint, uint, int, void> _glFramebufferTexture2D;
    private static delegate* unmanaged<uint, uint> _glCheckFramebufferStatus;
    private static delegate* unmanaged<int, uint*, void> _glDeleteFramebuffers;
    private static delegate* unmanaged<uint, void> _glBlendEquation;
    private static delegate* unmanaged<float, float, float, float, void> _glClearColor;
    private static delegate* unmanaged<uint, void> _glClear;
    private static delegate* unmanaged<int, int, int, int, void> _glScissor;
    private static delegate* unmanaged<int, int, int, int, void> _glViewport;

    public static void Initialize(Func<string, nint> getProcAddress, MewVGGLProfile profile)
    {
        if (_initialized)
        {
            // Entry points and shader sources are process-global; a second context cannot run a
            // different GL API surface in the same process.
            if (profile != _profile)
            {
                throw new InvalidOperationException(
                    $"MewVGGL is already initialized with profile {_profile}; it cannot be re-initialized with {profile}.");
            }

            return;
        }

        _getProcAddress = getProcAddress ?? throw new ArgumentNullException(nameof(getProcAddress));
        _profile = profile;

        Load();
        _initialized = true;
    }

    public static void EnsureLoaded()
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("OpenGL is not initialized. Call MewVGGL.Initialize(...) after creating a GL context.");
        }
    }

    private static nint LoadProc(string name)
    {
        var proc = _getProcAddress!(name);
        if (proc == nint.Zero)
        {
            throw new InvalidOperationException($"Missing GL entry point: {name}");
        }

        return proc;
    }

    private static void Load()
    {
        _glUseProgram = (delegate* unmanaged<uint, void>)LoadProc("glUseProgram");
        _glEnable = (delegate* unmanaged<uint, void>)LoadProc("glEnable");
        _glDisable = (delegate* unmanaged<uint, void>)LoadProc("glDisable");
        _glCullFace = (delegate* unmanaged<uint, void>)LoadProc("glCullFace");
        _glFrontFace = (delegate* unmanaged<uint, void>)LoadProc("glFrontFace");
        _glColorMask = (delegate* unmanaged<byte, byte, byte, byte, void>)LoadProc("glColorMask");
        _glActiveTexture = (delegate* unmanaged<uint, void>)LoadProc("glActiveTexture");
        _glBindTexture = (delegate* unmanaged<uint, uint, void>)LoadProc("glBindTexture");
        _glBindVertexArray = (delegate* unmanaged<uint, void>)LoadProc("glBindVertexArray");
        _glBindBuffer = (delegate* unmanaged<uint, uint, void>)LoadProc("glBindBuffer");
        _glBufferData = (delegate* unmanaged<uint, nint, void*, uint, void>)LoadProc("glBufferData");
        _glBufferSubData = (delegate* unmanaged<uint, nint, nint, void*, void>)LoadProc("glBufferSubData");
        _glFenceSync = (delegate* unmanaged<uint, uint, void*>)_getProcAddress!("glFenceSync");
        _glDeleteSync = (delegate* unmanaged<void*, void>)_getProcAddress!("glDeleteSync");
        _glGetSynciv = (delegate* unmanaged<void*, uint, int, int*, int*, void>)_getProcAddress!("glGetSynciv");
        _glEnableVertexAttribArray = (delegate* unmanaged<uint, void>)LoadProc("glEnableVertexAttribArray");
        _glDisableVertexAttribArray = (delegate* unmanaged<uint, void>)LoadProc("glDisableVertexAttribArray");
        _glVertexAttribPointer = (delegate* unmanaged<uint, int, uint, byte, int, void*, void>)LoadProc("glVertexAttribPointer");
        _glVertexAttrib4f = (delegate* unmanaged<uint, float, float, float, float, void>)LoadProc("glVertexAttrib4f");
        _glUniform1i = (delegate* unmanaged<int, int, void>)LoadProc("glUniform1i");
        _glUniform1f = (delegate* unmanaged<int, float, void>)LoadProc("glUniform1f");
        _glUniform2fv = (delegate* unmanaged<int, int, float*, void>)LoadProc("glUniform2fv");
        _glUniform4fv = (delegate* unmanaged<int, int, float*, void>)LoadProc("glUniform4fv");
        _glGenTextures = (delegate* unmanaged<int, uint*, void>)LoadProc("glGenTextures");
        _glDeleteTextures = (delegate* unmanaged<int, uint*, void>)LoadProc("glDeleteTextures");
        _glPixelStorei = (delegate* unmanaged<uint, int, void>)LoadProc("glPixelStorei");
        _glTexImage2D = (delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void>)LoadProc("glTexImage2D");
        _glTexSubImage2D = (delegate* unmanaged<uint, int, int, int, int, int, uint, uint, void*, void>)LoadProc("glTexSubImage2D");
        _glTexParameteri = (delegate* unmanaged<uint, uint, int, void>)LoadProc("glTexParameteri");
        _glGenerateMipmap = (delegate* unmanaged<uint, void>)LoadProc("glGenerateMipmap");
        _glDrawArrays = (delegate* unmanaged<uint, int, int, void>)LoadProc("glDrawArrays");
        // Instanced arrays are core from GL 3.3 and GLES 3.0; a GL 3.1 or 3.2 context may lack the divisor.
        _glDrawArraysInstanced = (delegate* unmanaged<uint, int, int, int, void>)_getProcAddress!("glDrawArraysInstanced");
        _glDrawElementsInstanced = (delegate* unmanaged<uint, int, uint, void*, int, void>)_getProcAddress!("glDrawElementsInstanced");
        _glVertexAttribDivisor = (delegate* unmanaged<uint, uint, void>)_getProcAddress!("glVertexAttribDivisor");
        _glBlendFuncSeparate = (delegate* unmanaged<uint, uint, uint, uint, void>)LoadProc("glBlendFuncSeparate");
        _glCreateShader = (delegate* unmanaged<uint, uint>)LoadProc("glCreateShader");
        _glShaderSource = (delegate* unmanaged<uint, int, byte**, int*, void>)LoadProc("glShaderSource");
        _glCompileShader = (delegate* unmanaged<uint, void>)LoadProc("glCompileShader");
        _glGetShaderiv = (delegate* unmanaged<uint, uint, int*, void>)LoadProc("glGetShaderiv");
        _glGetShaderInfoLog = (delegate* unmanaged<uint, int, int*, byte*, void>)LoadProc("glGetShaderInfoLog");
        _glCreateProgram = (delegate* unmanaged<uint>)LoadProc("glCreateProgram");
        _glAttachShader = (delegate* unmanaged<uint, uint, void>)LoadProc("glAttachShader");
        _glBindAttribLocation = (delegate* unmanaged<uint, uint, byte*, void>)LoadProc("glBindAttribLocation");
        _glLinkProgram = (delegate* unmanaged<uint, void>)LoadProc("glLinkProgram");
        _glGetProgramiv = (delegate* unmanaged<uint, uint, int*, void>)LoadProc("glGetProgramiv");
        _glGetProgramInfoLog = (delegate* unmanaged<uint, int, int*, byte*, void>)LoadProc("glGetProgramInfoLog");
        _glGetUniformLocation = (delegate* unmanaged<uint, byte*, int>)LoadProc("glGetUniformLocation");
        _glDeleteProgram = (delegate* unmanaged<uint, void>)LoadProc("glDeleteProgram");
        _glDeleteShader = (delegate* unmanaged<uint, void>)LoadProc("glDeleteShader");
        _glGenVertexArrays = (delegate* unmanaged<int, uint*, void>)LoadProc("glGenVertexArrays");
        _glGenBuffers = (delegate* unmanaged<int, uint*, void>)LoadProc("glGenBuffers");
        _glDeleteBuffers = (delegate* unmanaged<int, uint*, void>)LoadProc("glDeleteBuffers");
        _glDeleteVertexArrays = (delegate* unmanaged<int, uint*, void>)LoadProc("glDeleteVertexArrays");
        _glGetIntegerv = (delegate* unmanaged<uint, int*, void>)LoadProc("glGetIntegerv");
        _glGetString = (delegate* unmanaged<uint, byte*>)LoadProc("glGetString");
        _glGetError = (delegate* unmanaged<uint>)LoadProc("glGetError");
        _glGenFramebuffers = (delegate* unmanaged<int, uint*, void>)LoadProc("glGenFramebuffers");
        _glBindFramebuffer = (delegate* unmanaged<uint, uint, void>)LoadProc("glBindFramebuffer");
        _glFramebufferTexture2D = (delegate* unmanaged<uint, uint, uint, uint, int, void>)LoadProc("glFramebufferTexture2D");
        _glCheckFramebufferStatus = (delegate* unmanaged<uint, uint>)LoadProc("glCheckFramebufferStatus");
        _glDeleteFramebuffers = (delegate* unmanaged<int, uint*, void>)LoadProc("glDeleteFramebuffers");
        _glBlendEquation = (delegate* unmanaged<uint, void>)LoadProc("glBlendEquation");
        _glClearColor = (delegate* unmanaged<float, float, float, float, void>)LoadProc("glClearColor");
        _glClear = (delegate* unmanaged<uint, void>)LoadProc("glClear");
        _glScissor = (delegate* unmanaged<int, int, int, int, void>)LoadProc("glScissor");
        _glViewport = (delegate* unmanaged<int, int, int, int, void>)LoadProc("glViewport");
    }

    public static void UseProgram(int program) => _glUseProgram((uint)program);

    public static void Enable(EnableCap cap) => _glEnable((uint)cap);

    public static void Disable(EnableCap cap) => _glDisable((uint)cap);

    public static void CullFace(CullFaceMode mode) => _glCullFace((uint)mode);

    public static void FrontFace(FrontFaceDirection mode) => _glFrontFace((uint)mode);

    public static void ColorMask(bool r, bool g, bool b, bool a) => _glColorMask((byte)(r ? 1 : 0), (byte)(g ? 1 : 0), (byte)(b ? 1 : 0), (byte)(a ? 1 : 0));

    public static void ActiveTexture(TextureUnit texture) => _glActiveTexture((uint)texture);

    public static void BindTexture(TextureTarget target, int texture) => _glBindTexture((uint)target, (uint)texture);

    public static void BindVertexArray(int array) => _glBindVertexArray((uint)array);

    public static void BindBuffer(BufferTarget target, int buffer) => _glBindBuffer((uint)target, (uint)buffer);

    public static void BufferData(BufferTarget target, int size, ReadOnlySpan<NVGvertex> data, BufferUsageHint usage)
    {
        fixed (NVGvertex* ptr = data)
        {
            _glBufferData((uint)target, size, ptr, (uint)usage);
        }
    }

    public static void BufferDataOrphan(BufferTarget target, int size, BufferUsageHint usage)
        => _glBufferData((uint)target, size, null, (uint)usage);

    /// <summary>Whether the context has sync objects, which <see cref="FenceSync"/> and the calls after it need.</summary>
    public static bool HasFenceSync => _glFenceSync != null && _glDeleteSync != null && _glGetSynciv != null;

    /// <summary>Inserts a fence that signals once the GPU has finished every command issued before it.</summary>
    public static nint FenceSync() => (nint)_glFenceSync(GL_SYNC_GPU_COMMANDS_COMPLETE, 0);

    /// <summary>Reports, without waiting, whether the GPU has passed the fence.</summary>
    public static bool IsSyncSignaled(nint sync)
    {
        int status = 0;
        int length = 0;
        _glGetSynciv((void*)sync, GL_SYNC_STATUS, 1, &length, &status);
        return status == GL_SIGNALED;
    }

    public static void DeleteSync(nint sync) => _glDeleteSync((void*)sync);

    public static void BufferSubData(BufferTarget target, int offset, int size, ReadOnlySpan<NVGvertex> data)
    {
        fixed (NVGvertex* ptr = data)
        {
            _glBufferSubData((uint)target, offset, size, ptr);
        }
    }

    public static void BufferSubData(BufferTarget target, int offset, int size, ReadOnlySpan<System.Numerics.Vector4> data)
    {
        fixed (System.Numerics.Vector4* ptr = data)
        {
            _glBufferSubData((uint)target, offset, size, ptr);
        }
    }

    public static void BufferSubData<T>(BufferTarget target, int offset, int size, ReadOnlySpan<T> data)
        where T : unmanaged
    {
        fixed (T* ptr = data)
        {
            _glBufferSubData((uint)target, offset, size, ptr);
        }
    }

    public static void VertexAttrib4(int index, float x, float y, float z, float w) => _glVertexAttrib4f((uint)index, x, y, z, w);

    public static void EnableVertexAttribArray(int index) => _glEnableVertexAttribArray((uint)index);

    public static void DisableVertexAttribArray(int index) => _glDisableVertexAttribArray((uint)index);

    public static void VertexAttribPointer(int index, int size, VertexAttribPointerType type, bool normalized, int stride, int pointer)
        => _glVertexAttribPointer((uint)index, size, (uint)type, (byte)(normalized ? 1 : 0), stride, (void*)(nint)pointer);

    public static void Uniform1(int location, int v0) => _glUniform1i(location, v0);
    public static void Uniform1(int location, float v0) => _glUniform1f(location, v0);

    public static void Uniform2(int location, int count, ReadOnlySpan<float> value)
    {
        fixed (float* ptr = value)
        {
            _glUniform2fv(location, count, ptr);
        }
    }

    public static void Uniform4(int location, int count, ReadOnlySpan<float> value)
    {
        fixed (float* ptr = value)
        {
            _glUniform4fv(location, count, ptr);
        }
    }

    public static int GenTexture()
    {
        uint tex;
        _glGenTextures(1, &tex);
        return (int)tex;
    }

    public static void DeleteTexture(int texture)
    {
        var tex = (uint)texture;
        _glDeleteTextures(1, &tex);
    }

    public static void PixelStore(PixelStoreParameter pname, int param) => _glPixelStorei((uint)pname, param);

    public static void TexImage2D(TextureTarget target, int level, PixelInternalFormat internalFormat, int width, int height, int border, PixelFormat format, PixelType type, ReadOnlySpan<byte> data)
    {
        fixed (byte* ptr = data.Length == 0 ? null : data)
        {
            _glTexImage2D((uint)target, level, (int)internalFormat, width, height, border, (uint)format, (uint)type, ptr);
        }
    }

    public static void TexSubImage2D(TextureTarget target, int level, int xoffset, int yoffset, int width, int height, PixelFormat format, PixelType type, ReadOnlySpan<byte> data)
    {
        fixed (byte* ptr = data.Length == 0 ? null : data)
        {
            _glTexSubImage2D((uint)target, level, xoffset, yoffset, width, height, (uint)format, (uint)type, ptr);
        }
    }

    public static void TexParameter(TextureTarget target, TextureParameterName pname, int param) => _glTexParameteri((uint)target, (uint)pname, param);

    public static void GenerateMipmap(GenerateMipmapTarget target) => _glGenerateMipmap((uint)target);

    public static void DrawArrays(PrimitiveType mode, int first, int count) => _glDrawArrays((uint)mode, first, count);

    /// <summary>True when the context draws instances with per-instance attributes.</summary>
    public static bool SupportsInstancing => _glDrawArraysInstanced != null && _glVertexAttribDivisor != null;

    /// <summary>True when the context also draws indexed instances.</summary>
    public static bool SupportsIndexedInstancing => SupportsInstancing && _glDrawElementsInstanced != null;

    /// <summary>Draws instances of the triangles the bound element buffer lists as 16-bit indices from a byte offset.</summary>
    public static void DrawElementsInstanced(PrimitiveType mode, int count, int offset, int instances)
        => _glDrawElementsInstanced((uint)mode, count, 0x1403, (void*)(nint)offset, instances);

    public static void BufferData<T>(BufferTarget target, ReadOnlySpan<T> data, BufferUsageHint usage)
        where T : unmanaged
    {
        fixed (T* ptr = data)
        {
            _glBufferData((uint)target, data.Length * sizeof(T), ptr, (uint)usage);
        }
    }

    public static void DrawArraysInstanced(PrimitiveType mode, int first, int count, int instances)
        => _glDrawArraysInstanced((uint)mode, first, count, instances);

    public static void VertexAttribDivisor(int index, int divisor) => _glVertexAttribDivisor((uint)index, (uint)divisor);

    public static void BlendFuncSeparate(BlendingFactorSrc srcRGB, BlendingFactorDest dstRGB, BlendingFactorSrc srcAlpha, BlendingFactorDest dstAlpha)
        => _glBlendFuncSeparate((uint)srcRGB, (uint)dstRGB, (uint)srcAlpha, (uint)dstAlpha);

    public static int CreateShader(ShaderType type) => (int)_glCreateShader((uint)type);

    public static void ShaderSource(int shader, int count, string[] sources, int[]? lengths)
    {
        var source = string.Concat(sources);
        var utf8 = Encoding.UTF8.GetBytes(source);
        fixed (byte* pSource = utf8)
        {
            var strings = stackalloc byte*[1];
            strings[0] = pSource;
            var len = utf8.Length;
            _glShaderSource((uint)shader, 1, strings, &len);
        }
    }

    public static void CompileShader(int shader) => _glCompileShader((uint)shader);

    public static void GetShader(int shader, ShaderParameter pname, out int value)
    {
        fixed (int* p = &value)
        {
            _glGetShaderiv((uint)shader, (uint)pname, p);
        }
    }

    public static string GetShaderInfoLog(int shader)
    {
        var length = 0;
        _glGetShaderiv((uint)shader, 0x8B84, &length);
        if (length <= 1)
        {
            return string.Empty;
        }

        var buffer = stackalloc byte[length];
        var written = 0;
        _glGetShaderInfoLog((uint)shader, length, &written, buffer);
        return Encoding.UTF8.GetString(buffer, Math.Max(0, written));
    }

    public static int CreateProgram() => (int)_glCreateProgram();

    public static void AttachShader(int program, int shader) => _glAttachShader((uint)program, (uint)shader);

    public static void BindAttribLocation(int program, int index, string name)
    {
        var utf8 = Encoding.UTF8.GetBytes(name);
        fixed (byte* pName = utf8)
        {
            _glBindAttribLocation((uint)program, (uint)index, pName);
        }
    }

    public static void LinkProgram(int program) => _glLinkProgram((uint)program);

    public static void GetProgram(int program, GetProgramParameterName pname, out int value)
    {
        fixed (int* p = &value)
        {
            _glGetProgramiv((uint)program, (uint)pname, p);
        }
    }

    public static string GetProgramInfoLog(int program)
    {
        var length = 0;
        _glGetProgramiv((uint)program, 0x8B84, &length);
        if (length <= 1)
        {
            return string.Empty;
        }

        var buffer = stackalloc byte[length];
        var written = 0;
        _glGetProgramInfoLog((uint)program, length, &written, buffer);
        return Encoding.UTF8.GetString(buffer, Math.Max(0, written));
    }

    public static int GetUniformLocation(int program, string name)
    {
        var utf8 = Encoding.UTF8.GetBytes(name);
        fixed (byte* pName = utf8)
        {
            return _glGetUniformLocation((uint)program, pName);
        }
    }

    public static void DeleteProgram(int program) => _glDeleteProgram((uint)program);

    public static void DeleteShader(int shader) => _glDeleteShader((uint)shader);

    public static int GenVertexArray()
    {
        uint vao;
        _glGenVertexArrays(1, &vao);
        return (int)vao;
    }

    public static int GenBuffer()
    {
        uint buffer;
        _glGenBuffers(1, &buffer);
        return (int)buffer;
    }

    public static void DeleteBuffer(int buffer)
    {
        var b = (uint)buffer;
        _glDeleteBuffers(1, &b);
    }

    public static void DeleteVertexArray(int vao)
    {
        var v = (uint)vao;
        _glDeleteVertexArrays(1, &v);
    }

    /// <summary>The renderer name the current context reports, or an empty string when it reports none.</summary>
    public static string GetRenderer()
    {
        var name = _glGetString(GL_RENDERER);
        return name == null ? string.Empty : Marshal.PtrToStringUTF8((nint)name) ?? string.Empty;
    }

    public static int GetInteger(GetPName pname)
    {
        var value = 0;
        _glGetIntegerv((uint)pname, &value);
        return value;
    }

    public static uint GetError() => _glGetError == null ? 0u : _glGetError();

    public static void GetViewport(out int x, out int y, out int width, out int height)
    {
        var values = stackalloc int[4];
        _glGetIntegerv((uint)GetPName.Viewport, values);
        x = values[0];
        y = values[1];
        width = values[2];
        height = values[3];
    }

    public static int GenFramebuffer()
    {
        uint fb;
        _glGenFramebuffers(1, &fb);
        return (int)fb;
    }

    public static void BindFramebuffer(FramebufferTarget target, int framebuffer) => _glBindFramebuffer((uint)target, (uint)framebuffer);




    public static void FramebufferTexture2D(FramebufferTarget target, FramebufferAttachment attachment, TextureTarget textarget, int texture, int level)
        => _glFramebufferTexture2D((uint)target, (uint)attachment, (uint)textarget, (uint)texture, level);


    public static FramebufferErrorCode CheckFramebufferStatus(FramebufferTarget target)
        => (FramebufferErrorCode)(int)_glCheckFramebufferStatus((uint)target);

    public static void DeleteFramebuffer(int framebuffer)
    {
        var fb = (uint)framebuffer;
        _glDeleteFramebuffers(1, &fb);
    }


    public static void BlendEquation(BlendEquationMode mode) => _glBlendEquation((uint)mode);

    public static void ClearColor(float r, float g, float b, float a) => _glClearColor(r, g, b, a);

    public static void Clear(ClearBufferMask mask) => _glClear((uint)mask);

    public static void Scissor(int x, int y, int width, int height) => _glScissor(x, y, width, height);
    public static void Viewport(int x, int y, int width, int height) => _glViewport(x, y, width, height);

    public static void BufferData(BufferTarget target, int size, ReadOnlySpan<float> data, BufferUsageHint usage)
    {
        fixed (float* ptr = data)
        {
            _glBufferData((uint)target, size, ptr, (uint)usage);
        }
    }
}
