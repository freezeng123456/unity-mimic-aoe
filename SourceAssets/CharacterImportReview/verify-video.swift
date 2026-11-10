import Foundation
import AVFoundation
import ImageIO
import UniformTypeIdentifiers
let url=URL(fileURLWithPath:CommandLine.arguments[1])
let asset=AVURLAsset(url:url)
let gen=AVAssetImageGenerator(asset:asset);gen.appliesPreferredTrackTransform=true
gen.requestedTimeToleranceBefore = .zero
gen.requestedTimeToleranceAfter = .zero
let output=URL(fileURLWithPath:CommandLine.arguments[2])
try FileManager.default.createDirectory(at:output,withIntermediateDirectories:true)
let tracks=asset.tracks(withMediaType:.video)
print("duration=\(asset.duration.seconds) width=\(tracks[0].naturalSize.width) height=\(tracks[0].naturalSize.height) fps=\(tracks[0].nominalFrameRate)")
let sampleTimes = CommandLine.arguments.count > 3
    ? CommandLine.arguments[3].split(separator: ",").compactMap { Double($0) }
    : [1.0,4.0,5.0,6.0,11.5]
for second in sampleTimes {
 var actualTime = CMTime.zero
 let cg=try gen.copyCGImage(at:CMTime(seconds:second,preferredTimescale:600),actualTime:&actualTime)
 let dest=CGImageDestinationCreateWithURL(output.appendingPathComponent("decoded-\(second).png") as CFURL,UTType.png.identifier as CFString,1,nil)!
 CGImageDestinationAddImage(dest,cg,nil)
 if !CGImageDestinationFinalize(dest){fatalError("Could not decode preview")}
 print("requested=\(second) decoded=\(actualTime.seconds)")
}
