using MessagePack;

namespace OneApi.Common.Dispatch;

/// <summary>
/// Provider 到网关这一跳的内部帧。公开入口不读它：网关编成调用方协议的 SSE
/// （<see cref="Meeko.Contracts.Demux.Dispatch.DispatchFrameType.Sse"/>）再交回去。
/// 渠道若还留着上游原文，只填 <see cref="StreamingContentType.RawSse"/> 和 <see cref="Text"/>。
/// </summary>
[MessagePackObject]
public partial class StreamingChunkDto
{
    [Key(0)] public StreamingContentType ContentType { get; set; }

    [Key(1)] public string? AuthorRole { get; set; }

    [Key(2)] public string? ModelId { get; set; }

    [Key(3)] public bool Done { get; set; }

    /// <summary>正文、思考，或一行原始 SSE。哪种由 <see cref="ContentType"/> 决定。</summary>
    [Key(4)] public string? Text { get; set; }

    /// <summary>上游给思考块或工具调用附带的签名。</summary>
    [Key(5)] public string? ReasoningSignature { get; set; }

    /// <summary>
    /// 终止原因。Gemini 的思考块会把这里标成 <c>thought</c>，那是标签，不是终止。
    /// </summary>
    [Key(6)] public string? FinishReason { get; set; }

    [Key(7)] public ToolCallChunk? ToolCall { get; set; }

    [Key(8)] public Dictionary<string, long>? Usage { get; set; }

    [Key(9)] public ChunkError? Error { get; set; }

    /// <summary>
    /// 上游积分（Kiro 的 credits 之类），随 <see cref="StreamingContentType.Usage"/> 帧带。
    /// 不放进 <see cref="Usage"/>：那是 long 字典，积分常是小数（0.028），塞进去就被截成 0。
    /// 是累计值，多帧时取最后一次报的。
    /// </summary>
    [Key(10)] public decimal? Credits { get; set; }

    /// <summary>
    /// 上游给的一段原样 JSON。<see cref="StreamingContentType.NativeBlock"/> 上是一个完整的内容块：
    /// 上游自己执行的工具调用和它的结果（联网搜索的 <c>server_tool_use</c>、<c>web_search_tool_result</c>）。
    /// <see cref="StreamingContentType.Citation"/> 上是一条引用对象（Anthropic 的 <c>citations_delta.citation</c>）。
    /// 它们是回复的一部分，产品要显示、要把整条回复存下来、下一轮要原样带回去，所以不拆成别的字段。
    /// </summary>
    [Key(11)] public string? NativeBlockJson { get; set; }

    /// <summary>
    /// 这一片是一个新内容块的第一片：上游把前一个块收了尾、另开了一个，哪怕两个块是同一种。
    /// Anthropic 把正文拆成好几个 text 块，一条引用管的正好是它所在的那一块；不记断在哪里，
    /// 引用就对不上它引的那句话，回复也没法原样带回给模型。
    /// </summary>
    [Key(12)] public bool NewBlock { get; set; }

    /// <summary>
    /// 被上游隐去内容的思考块（Anthropic 的 <c>redacted_thinking.data</c>），随 <see cref="StreamingContentType.Thinking"/> 帧带。
    /// 以前这个契约里没有它，这种块经过平台管道就没了。
    /// </summary>
    [Key(13)] public string? RedactedThinkingData { get; set; }

    /// <summary>停下来的详细说明，上游原文（Anthropic 的 <c>stop_details</c>：拒答是哪一类、为什么），和 <see cref="FinishReason"/> 同一帧。</summary>
    [Key(14)] public string? StopDetailsJson { get; set; }

    public static StreamingChunkDto Failed(string message, string? code, Dictionary<string, string>? parms = null)
        => new()
        {
            Done = true,
            Error = new ChunkError { Message = message, Code = code, Params = parms },
        };
}

/// <summary>一次工具调用。名字和 id 在开始时给出，参数 JSON 随后按片段追加。</summary>
[MessagePackObject]
public sealed class ToolCallChunk
{
    [Key(0)] public string? Name { get; set; }

    [Key(1)] public string? Id { get; set; }

    [Key(2)] public string? Arguments { get; set; }
}

/// <summary>这一帧失败时的错误。成功帧不带。</summary>
[MessagePackObject]
public sealed class ChunkError
{
    [Key(0)] public string? Message { get; set; }

    [Key(1)] public string? Code { get; set; }

    [Key(2)] public Dictionary<string, string>? Params { get; set; }
}

public enum StreamingContentType : byte
{
    Text = 0,
    FunctionCall = 1,
    Usage = 2,
    Thinking = 3,
    RawSse = 4,

    /// <summary>规范帧装不下的一整块内容，见 <see cref="StreamingChunkDto.NativeBlockJson"/>。数值和 ChatTransit 的同名项一致。</summary>
    NativeBlock = 5,

    /// <summary>
    /// 一条引用：它所在的那个正文块里的话引自哪里，引用对象在 <see cref="StreamingChunkDto.NativeBlockJson"/>。
    /// 数值和 ChatTransit 的同名项一致。
    /// </summary>
    Citation = 6,
}
