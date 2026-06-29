//Version 1.2
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PerlinNoise
{
    private static int permSize = 256;
    int[] permutation;
    System.Random rng = new System.Random();
    public PerlinNoise(){
        permutation =  new int[2*permSize];
        for(int i = 0; i < permSize; i++){
            permutation[i] = i;
        }
        permutation = Shuffle(permutation,permSize);
        for(int i = permSize; i < 2*permSize;i++){
            permutation[i] = permutation[i-permSize];
        }
    }    
    public float Noise2D(float x, float y){
        int X = Mathf.FloorToInt(x) & 255;
        int Y = Mathf.FloorToInt(y) & 255;
        float xf = x-Mathf.FloorToInt(x);
        float yf = y-Mathf.FloorToInt(y);

        //Corner Vectors
        Vector2 topRight = new Vector2(xf-1.0f, yf-1.0f);
        Vector2 topLeft = new Vector2(xf, yf-1.0f);
        Vector2 bottomRight = new Vector2(xf-1.0f, yf);
        Vector2 bottomLeft = new Vector2(xf, yf);

        //Values for Each Corner
        int ValTopLeft = permutation[permutation[X] + Y + 1];
        int ValTopRight = permutation[permutation[X + 1] + Y + 1];
        int ValBottomLeft = permutation[permutation[X] + Y];
        int ValBottomRight = permutation[permutation[X + 1] + Y];

        //Dot products for each corner
        float dotTopRight = Vector2.Dot(topRight,GetConstVec(ValTopRight));
        float dotTopLeft = Vector2.Dot(topLeft,GetConstVec(ValTopLeft));
        float dotBottomRight = Vector2.Dot(bottomRight,GetConstVec(ValBottomRight));
        float dotBottomLeft = Vector2.Dot(bottomLeft,GetConstVec(ValBottomLeft));

        //Faded values and Lerps
        float u = Fade(xf);
        float v = Fade(yf);
        float x1 = Lerp(u, dotBottomLeft, dotBottomRight);
        float x2 = Lerp(u, dotTopLeft, dotTopRight);
        float result = Lerp(v, x1, x2);        
        return result;
    }
    private Vector2 GetConstVec(int v){
        int h = v % 4;
        switch(h)
        {
            case 0: return new Vector2(1.0f,1.0f).normalized;
            case 1: return new Vector2(-1.0f,1.0f).normalized;
            case 2: return new Vector2(-1.0f,-1.0f).normalized;
            default: return new Vector2(1.0f,-1.0f).normalized;
        }
    }
    private float Lerp(float t, float a1, float a2){
        return a1 + t * (a2 - a1);
    }
    private float Fade(float a){
        return ((6*a - 15)*a + 10)*a*a*a;
    }
    private int[] Shuffle(int[] ArrToShuffle, int CurrentSize){
        while (CurrentSize > 1)
        {
            CurrentSize--;
            //Working backwards, so we exclude all already covered indices - the argument is the max value of the integer
            int k = rng.Next(CurrentSize + 1);
            int value = ArrToShuffle[k];
            ArrToShuffle[k] = ArrToShuffle[CurrentSize];
            ArrToShuffle[CurrentSize] = value;
        }
        return ArrToShuffle;
    }
}
