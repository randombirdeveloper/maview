using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using RemoteDesk.Transport;
using RemoteDesk.Transport.Codecs;
using RemoteDesk.Transport.Streams;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class TransportSecurityAndCryptoTests
{
    [Fact]
    public async Task StreamEncryptedChannel_WhenReflectedOrReplayed_ThrowsCryptographicException()
    {
        var ct = TestContext.Current.CancellationToken;
        var queue = Channel.CreateUnbounded<byte[]>();
        byte[] key = new byte[32];
        RandomNumberGenerator.Fill(key);

        var senderSecurity = new ChannelSecurityContext
        {
            SendKey = key,
            ReceiveKey = key,
            SendDirection = 1,
            ExpectedReceiveDirection = 2
        };
        var receiverSecurity = new ChannelSecurityContext
        {
            SendKey = key,
            ReceiveKey = key,
            SendDirection = 2,
            ExpectedReceiveDirection = 1
        };

        await using var sender = new StreamEncryptedChannel(queue.Reader, queue.Writer, senderSecurity);
        await using var receiver = new StreamEncryptedChannel(queue.Reader, queue.Writer, receiverSecurity);

        await sender.SendAsync(Encoding.UTF8.GetBytes("Frame-1"), ct);
        var frame1Bytes = await queue.Reader.ReadAsync(ct);

        await Should.ThrowAsync<CryptographicException>(async () =>
        {
            await sender.SendAsync(frame1Bytes, ct);
            await sender.ReceiveAsync(ct);
        });

        await queue.Writer.WriteAsync(frame1Bytes, ct);
        var decrypted1 = await receiver.ReceiveAsync(ct);
        Encoding.UTF8.GetString(decrypted1.Span).ShouldBe("Frame-1");

        await queue.Writer.WriteAsync(frame1Bytes, ct);
        await Should.ThrowAsync<CryptographicException>(async () =>
        {
            await receiver.ReceiveAsync(ct);
        });
    }

    [Fact]
    public void PacketFrameCodec_WhenInvalidLengthOrKind_ThrowsInvalidDataException()
    {
        byte[] corruptFrame = new byte[PacketFrameCodec.HeaderSize + 4];
        corruptFrame[0] = 255;
        Should.Throw<InvalidDataException>(() => PacketFrameCodec.Decode(corruptFrame));

        byte[] overflowFrame = new byte[PacketFrameCodec.HeaderSize];
        overflowFrame[0] = (byte)TransportPacketKind.ChatMessage;
        BitConverter.GetBytes(int.MaxValue).CopyTo(overflowFrame.AsSpan(5, 4));
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(overflowFrame, 5, 4);
        }

        Should.Throw<InvalidDataException>(() => PacketFrameCodec.Decode(overflowFrame));
    }

    [Fact]
    public void SessionTelemetryTracker_WhenInitialized_HasZeroRatesAndResetsCleanly()
    {
        var tracker = new SessionTelemetryTracker(TimeProvider.System);
        var initial = tracker.GetSnapshot();

        initial.Fps.ShouldBe(0);
        initial.KilobytesPerSecond.ShouldBe(0);
        initial.TotalFrames.ShouldBe(0);
        initial.TotalBytes.ShouldBe(0);

        tracker.RecordFrame(1024);
        tracker.Reset();
        var afterReset = tracker.GetSnapshot();

        afterReset.TotalFrames.ShouldBe(0);
        afterReset.TotalBytes.ShouldBe(0);
        afterReset.Fps.ShouldBe(0);
    }

    [Fact]
    public void SessionTelemetryTracker_WhenTimingAndResolutionRecorded_ReflectsInSnapshot()
    {
        var tracker = new SessionTelemetryTracker(TimeProvider.System);
        tracker.RecordTiming(4, 2);
        tracker.RecordResolution(1920, 1080);
        tracker.RecordRtt(15);
        var snapshot = tracker.GetSnapshot();

        snapshot.CaptureDurationMs.ShouldBe(4);
        snapshot.RenderDurationMs.ShouldBe(2);
        snapshot.ResolutionWidth.ShouldBe(1920);
        snapshot.ResolutionHeight.ShouldBe(1080);
        snapshot.RttMs.ShouldBe(15);
    }
}
