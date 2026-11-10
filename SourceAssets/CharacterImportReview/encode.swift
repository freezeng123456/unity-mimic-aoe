import Foundation
import AVFoundation
import CoreVideo
import ImageIO
import CoreGraphics

let directory = URL(fileURLWithPath:CommandLine.arguments[1])
let output = URL(fileURLWithPath:CommandLine.arguments[2])
let bitRate = CommandLine.arguments.count > 3 ? Int(CommandLine.arguments[3])! : 5_000_000
let files = try FileManager.default.contentsOfDirectory(at:directory,includingPropertiesForKeys:nil).filter{$0.pathExtension == "png"}.sorted{$0.lastPathComponent < $1.lastPathComponent}
if FileManager.default.fileExists(atPath:output.path){try FileManager.default.removeItem(at:output)}
let writer=try AVAssetWriter(outputURL:output,fileType:.mp4)
let input=AVAssetWriterInput(mediaType:.video,outputSettings:[AVVideoCodecKey:AVVideoCodecType.h264,AVVideoWidthKey:1280,AVVideoHeightKey:720,AVVideoCompressionPropertiesKey:[AVVideoAverageBitRateKey:bitRate,AVVideoProfileLevelKey:AVVideoProfileLevelH264HighAutoLevel]])
let adaptor=AVAssetWriterInputPixelBufferAdaptor(assetWriterInput:input,sourcePixelBufferAttributes:[kCVPixelBufferPixelFormatTypeKey as String:kCVPixelFormatType_32ARGB,kCVPixelBufferWidthKey as String:1280,kCVPixelBufferHeightKey as String:720,kCVPixelBufferCGImageCompatibilityKey as String:true,kCVPixelBufferCGBitmapContextCompatibilityKey as String:true])
writer.add(input);writer.startWriting();writer.startSession(atSourceTime:.zero)
for (index,url) in files.enumerated(){
    while !input.isReadyForMoreMediaData {if writer.status == .failed{fatalError(String(describing:writer.error))};Thread.sleep(forTimeInterval:0.002)}
    autoreleasepool {
        let source=CGImageSourceCreateWithURL(url as CFURL,nil)!
        let image=CGImageSourceCreateImageAtIndex(source,0,nil)!
        var pixel:CVPixelBuffer?
        CVPixelBufferPoolCreatePixelBuffer(nil,adaptor.pixelBufferPool!,&pixel)
        let buffer=pixel!;CVPixelBufferLockBaseAddress(buffer,[])
        let context=CGContext(data:CVPixelBufferGetBaseAddress(buffer),width:1280,height:720,bitsPerComponent:8,bytesPerRow:CVPixelBufferGetBytesPerRow(buffer),space:CGColorSpaceCreateDeviceRGB(),bitmapInfo:CGImageAlphaInfo.noneSkipFirst.rawValue)!
        context.draw(image,in:CGRect(x:0,y:0,width:1280,height:720))
        CVPixelBufferUnlockBaseAddress(buffer,[])
        if !adaptor.append(buffer,withPresentationTime:CMTime(value:Int64(index),timescale:30)){fatalError(String(describing:writer.error))}
    }
}
input.markAsFinished()
let done=DispatchSemaphore(value:0);writer.finishWriting{done.signal()};done.wait()
if writer.status != .completed{fatalError(String(describing:writer.error))}
print("Encoded \(files.count) frames: \(output.path)")
