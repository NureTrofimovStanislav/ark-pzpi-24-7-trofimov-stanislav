namespace OrderPricing.Before {
// Calculates the price.
internal static class OrderCalc {
public static decimal calc(decimal p,int q,bool vip) {
if(p<0) throw new ArgumentOutOfRangeException("unitPrice");
if(q<=0) throw new ArgumentOutOfRangeException("quantity");
decimal s=p*q;
if(vip && q>=10) { s=s*0.9m; }
return Math.Round(s,2,MidpointRounding.AwayFromZero);
}
}
}
