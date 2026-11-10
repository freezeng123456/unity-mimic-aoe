import Foundation
import AVFoundation
import CoreVideo

// Decode every frame before deleting intermediate PNGs.
let asset = AVURLAsset(url: URL(fileURLWithPath: CommandLine.arguments[1]))
let expected = Int(CommandLine.arguments[2])!
guard let track = asset.tracks(withMediaType: .video).first else { fatalError("No video track") }
let reader = try AVAssetReader(asset: asset)
let output = AVAssetReaderTrackOutput(track: track, outputSettings: [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA])
output.alwaysCopiesSampleData = false
reader.add(output)
guard reader.startReading() else { fatalError(String(describing: reader.error)) }
var frames = 0
while autoreleasepool(invoking: { () -> Bool in
    guard output.copyNextSampleBuffer() != nil else { return false }
    frames += 1
    return true
}) {}
guard reader.status == .completed && frames == expected else {
    fatalError("Decode failed frames=\(frames) status=\(reader.status.rawValue) error=\(String(describing: reader.error))")
}
print("FULL_DECODE_PASS frames=\(frames) duration=\(asset.duration.seconds)")
