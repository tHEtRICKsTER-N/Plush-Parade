#import <UIKit/UIKit.h>
extern "C" void PlushLightImpact()
{
    static UIImpactFeedbackGenerator *impact;
    if (!impact) impact = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    [impact impactOccurred];
}
