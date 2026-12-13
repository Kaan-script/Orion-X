#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer *orionSynth = nil;

extern "C" {

    void _OrionSpeak(const char *text, const char *lang)
    {
        if (text == NULL) return;

        if (orionSynth == nil)
        {
            orionSynth = [[AVSpeechSynthesizer alloc] init];

            // Telefon sessiz moddayken de konussun (gorme engelli kullanicilar icin onemli)
            AVAudioSession *session = [AVAudioSession sharedInstance];
            [session setCategory:AVAudioSessionCategoryPlayback
                     withOptions:AVAudioSessionCategoryOptionMixWithOthers
                           error:nil];
            [session setActive:YES error:nil];
        }

        NSString *t = [NSString stringWithUTF8String:text];
        NSString *l = (lang != NULL) ? [NSString stringWithUTF8String:lang] : @"tr-TR";

        if ([orionSynth isSpeaking])
            [orionSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];

        AVSpeechUtterance *u = [AVSpeechUtterance speechUtteranceWithString:t];
        u.voice = [AVSpeechSynthesisVoice voiceWithLanguage:l];
        u.rate  = AVSpeechUtteranceDefaultSpeechRate;
        [orionSynth speakUtterance:u];
    }

    void _OrionStopSpeaking()
    {
        if (orionSynth != nil && [orionSynth isSpeaking])
            [orionSynth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    }

}