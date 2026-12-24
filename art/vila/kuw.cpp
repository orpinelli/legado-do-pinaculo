// Kuwahara generalizado (8 setores, alinhado a direcao local): da o aspecto de pincelada. rgba 8 bits, alfa preservado.
#include <cstdio>
#include <cstdlib>
#include <cmath>
#include <vector>
#include <algorithm>
using namespace std; typedef unsigned char u8;
int main(int c,char**v){int W=atoi(v[1]),H=atoi(v[2]);float R=atof(v[3]),Q=atof(v[4]);vector<u8>s(W*H*4);if(fread(s.data(),1,s.size(),stdin)!=s.size())return 1;vector<u8>o=s;
 vector<float>g(W*H),E(W*H),F(W*H),G(W*H);for(int i=0;i<W*H;i++)g[i]=.3f*s[i*4]+.59f*s[i*4+1]+.11f*s[i*4+2];
 auto at=[&](vector<float>&a,int x,int y){return a[min(max(y,0),H-1)*W+min(max(x,0),W-1)];};
 for(int y=0;y<H;y++)for(int x=0;x<W;x++){float a=at(g,x+1,y-1)+2*at(g,x+1,y)+at(g,x+1,y+1)-at(g,x-1,y-1)-2*at(g,x-1,y)-at(g,x-1,y+1),b=at(g,x-1,y+1)+2*at(g,x,y+1)+at(g,x+1,y+1)-at(g,x-1,y-1)-2*at(g,x,y-1)-at(g,x+1,y-1);E[y*W+x]=a*a;F[y*W+x]=a*b;G[y*W+x]=b*b;}
 auto blur=[&](vector<float>&a){vector<float>t(W*H);const int r=4;float k[9],sm=0;for(int i=-r;i<=r;i++)sm+=k[i+r]=exp(-i*i/8.f);for(int y=0;y<H;y++)for(int x=0;x<W;x++){float q=0;for(int i=-r;i<=r;i++)q+=k[i+r]*at(a,x+i,y);t[y*W+x]=q/sm;}for(int y=0;y<H;y++)for(int x=0;x<W;x++){float q=0;for(int i=-r;i<=r;i++)q+=k[i+r]*at(t,x,y+i);a[y*W+x]=q/sm;}};
 blur(E);blur(F);blur(G);int r=ceil(R*1.6);
 for(int y=0;y<H;y++)for(int x=0;x<W;x++){int i=y*W+x;if(!s[i*4+3])continue;float e=E[i],f=F[i],h=G[i],d=sqrt((e-h)*(e-h)+4*f*f),l1=(e+h+d)/2,l2=(e+h-d)/2,ph=atan2(l1-e,-f+1e-6f),A=l1+l2>0?(l1-l2)/(l1+l2):0;if(fabs(f)<1e-6)ph=e>h?1.5708f:0;
  float ax=1+A*.6f,ca=cos(ph),sa=sin(ph);float m[8][3]={},q[8][3]={},w[8]={};
  for(int j=-r;j<=r;j++)for(int k=-r;k<=r;k++){int X=x+k,Y=y+j;if(X<0||Y<0||X>=W||Y>=H)continue;float u=(ca*k+sa*j)/ax,z=(-sa*k+ca*j)*ax,D=u*u+z*z;if(D>R*R)continue;const u8*p=&s[(Y*W+X)*4];if(p[3]<8)continue;float t=atan2(z,u)/.785398f+8;float gw=exp(-D/(R*R*.5f))*p[3]/255.f;int a=(int)floor(t);float fr=t-a;
   for(int n=0;n<2;n++){int S=(a+n)&7;float ww=gw*(n?fr:1-fr);w[S]+=ww;for(int C=0;C<3;C++){m[S][C]+=ww*p[C];q[S][C]+=ww*p[C]*p[C];}}}
  float T=0,O[3]={};for(int S=0;S<8;S++){if(w[S]<1e-4)continue;float sd=0;for(int C=0;C<3;C++){m[S][C]/=w[S];sd+=fabs(q[S][C]/w[S]-m[S][C]*m[S][C]);}float k=1/(1+pow(sqrt(sd)*Q,8));k=max(k,1e-12f);T+=k;for(int C=0;C<3;C++)O[C]+=k*m[S][C];}
  if(T>0)for(int C=0;C<3;C++)o[i*4+C]=(u8)min(255.f,O[C]/T+.5f);}
 fwrite(o.data(),1,o.size(),stdout);}
