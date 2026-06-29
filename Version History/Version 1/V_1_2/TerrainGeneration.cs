//Version 1.2
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TerrainGeneration
{
    int localSeed;
    TerrainType[,] TerrArr;
    public TerrainGeneration(int mapWidth, int mapHeight, int seed = -1){
        localSeed = seed;
        TerrArr = new TerrainType[mapWidth,mapHeight];
    }
    public TerrainType[,] GenerateTerrain(){
        //Random Number Generator
        System.Random rng;
        if(localSeed != -1){
            rng = new System.Random(localSeed);
        }else{
            rng = new System.Random();
        }
        //Perlin Noise
        PerlinNoise pN = new PerlinNoise();
        
        //Ocean
        int OceanDir = GenerateOcean(rng, pN);
        CleanupOceanPools(OceanDir);
        //Mountains
        GenerateMountains(pN,OceanDir);
        //Rivers
        GenerateRivers(rng,pN, OceanDir);
        //Forests
        GenerateForests(rng);
        //Grasslands and Deserts
        GenerateGrasslandAndDesert(rng);
        return TerrArr;
    }
    private int GenerateOcean(System.Random rng, PerlinNoise pN){
        //Randomised direction
        int OceanDirInt = rng.Next(0,4);
        //Getting map width and height
        int mapWidth = TerrArr.GetLength(0);
        int mapHeight = TerrArr.GetLength(1);
        //Declaring variables
        int mapLimitOcean = -1;
        float noiseOffset = -1.0f;
        //Adjustable properties
        float Frequency = 0.89f;
        float Amplitude = 0.12f * (float)mapWidth;
        //Noise Offset makes the coastline jagged
        switch(OceanDirInt)
        {
            case 0: //North
                    mapLimitOcean = Mathf.FloorToInt((0.8f)*(float)mapHeight);
                    for(int y = 0; y < mapHeight; y++){
                        for(int x = 0; x < mapWidth; x++){
                            noiseOffset = Mathf.FloorToInt(pN.Noise2D(x*Frequency,y*Frequency) * Amplitude);
                            if(y >= mapLimitOcean + noiseOffset){
                                TerrArr[x,y] = TerrainType.Ocean;
                            }else{
                                TerrArr[x,y] = TerrainType.Grassland;
                            }
                        }
                    }
                    break;
            case 1: //East
                    mapLimitOcean = Mathf.FloorToInt((0.8f)*(float)mapWidth);
                    for(int x = 0; x < mapWidth; x++){
                        for(int y = 0; y < mapHeight; y++){
                            noiseOffset =  Mathf.FloorToInt(pN.Noise2D(x*Frequency,y*Frequency) * Amplitude);
                            if(x >= mapLimitOcean + noiseOffset){
                                TerrArr[x,y] = TerrainType.Ocean;
                            }else{
                                TerrArr[x,y] = TerrainType.Grassland;
                            }
                        }
                    }
                    break;
            case 2: //South
                    mapLimitOcean = Mathf.FloorToInt((0.2f)*(float)mapHeight);
                    for(int y = 0; y < mapHeight; y++){
                        for(int x = 0; x < mapWidth; x++){
                            noiseOffset = Mathf.FloorToInt( pN.Noise2D(x*Frequency,y*Frequency) * Amplitude);
                            if(y <= mapLimitOcean + noiseOffset){
                                TerrArr[x,y] = TerrainType.Ocean;
                            }else{
                                TerrArr[x,y] = TerrainType.Grassland;
                            }
                        }
                    }
                    break;
            default: //West
                    mapLimitOcean = Mathf.FloorToInt((0.2f)*(float)mapWidth);
                    for(int x = 0; x < mapWidth; x++){
                        for(int y = 0; y < mapHeight; y++){
                            noiseOffset =  Mathf.FloorToInt(pN.Noise2D(x*Frequency,y*Frequency) * Amplitude);
                            if(x <= mapLimitOcean + noiseOffset){
                                TerrArr[x,y] = TerrainType.Ocean;
                            }else{
                                TerrArr[x,y] = TerrainType.Grassland;
                            }
                        }
                    }
                    break;
        }
        return OceanDirInt;
    }
    private void CleanupOceanPools(int oceanDirection){
        //Getting map dimensions
        int mapWidth = TerrArr.GetLength(0);
        int mapHeight = TerrArr.GetLength(1);
        //Setting up array
        bool[,] visited = new bool[mapWidth, mapHeight];
        
        // Start flood fill from the ocean edge based on direction
        Queue<Vector2Int> floodQueue = new Queue<Vector2Int>();
        
        // Seed the flood fill from the appropriate edge
        switch(oceanDirection)
        {
            case 0: // North - start from top edge
                for(int x = 0; x < mapWidth; x++)
                    if(TerrArr[x, mapHeight-1] == TerrainType.Ocean)
                        floodQueue.Enqueue(new Vector2Int(x, mapHeight-1));
                break;
            case 1: // East - start from right edge  
                for(int y = 0; y < mapHeight; y++)
                    if(TerrArr[mapWidth-1, y] == TerrainType.Ocean)
                        floodQueue.Enqueue(new Vector2Int(mapWidth-1, y));
                break;
            case 2: // South - start from bottom edge
                for(int x = 0; x < mapWidth; x++)
                    if(TerrArr[x, 0] == TerrainType.Ocean)
                        floodQueue.Enqueue(new Vector2Int(x, 0));
                break;
            case 3: // West - start from left edge
                for(int y = 0; y < mapHeight; y++)
                    if(TerrArr[0, y] == TerrainType.Ocean)
                        floodQueue.Enqueue(new Vector2Int(0, y));
                break;
        }
        
        // Flood fill to mark all connected ocean tiles
        while(floodQueue.Count > 0)
        {
            Vector2Int current = floodQueue.Dequeue();
            if(visited[current.x, current.y]) continue;
            visited[current.x, current.y] = true;
            
            // Check 4 adjacent tiles
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach(Vector2Int dir in directions)
            {
                Vector2Int next = current + dir;
                if(GlobalHelpers.IsValidCoordinate(next, mapWidth,mapHeight) && !visited[next.x, next.y] && TerrArr[next.x, next.y] == TerrainType.Ocean)
                {
                    floodQueue.Enqueue(next);
                }
            }
        }
        // Convert unvisited ocean tiles (disconnected pools) to grassland
        for(int x = 0; x < mapWidth; x++)
        {
            for(int y = 0; y < mapHeight; y++)
            {
                if(TerrArr[x,y] == TerrainType.Ocean && !visited[x,y])
                {
                    TerrArr[x,y] = TerrainType.Grassland;
                }
            }
        }
    }
    private void GenerateMountains(PerlinNoise pN, int OceanDirection){
        //Getting map width and height
        int mapWidth = TerrArr.GetLength(0);
        int mapHeight = TerrArr.GetLength(1);
        //Declaring values
        float bias = -1.0f;
        float mountainNoise = -1.0f;
        float trueMountainValue = -1.0f;
        //Adjustable Parameters
        float mountainScale = 0.08f;
        float mountainThreshold = 0.51f;
        //Bias the values towards the opposite direction from the ocean, then use noise to identify places where the threshold is high enough for a mountain
        switch(OceanDirection)
        {
            case 0: for(int x = 0; x < mapWidth; x++){
                        for(int y = 0; y < mapHeight; y++){
                            bias = 1.0f -((float)y/(float)mapHeight);
                            mountainNoise = (pN.Noise2D(x * mountainScale, y * mountainScale) + 1)/2;
                            trueMountainValue = mountainNoise * bias;
                            if(trueMountainValue > mountainThreshold && TerrArr[x,y] != TerrainType.Ocean){
                                TerrArr[x,y] = TerrainType.Mountain;
                            }
                        }
                    }
                    break;
            case 1: for(int x = 0; x < mapWidth; x++){
                        for(int y = 0; y < mapHeight; y++){
                            bias = 1.0f -((float)x/(float)mapWidth);
                            mountainNoise = (pN.Noise2D(x * mountainScale, y * mountainScale) + 1)/2;
                            trueMountainValue = mountainNoise * bias;
                            if(trueMountainValue > mountainThreshold && TerrArr[x,y] != TerrainType.Ocean){
                                TerrArr[x,y] = TerrainType.Mountain;
                            }
                        }
                    }
                    break;
            case 2: for(int x = 0; x < mapWidth; x++){
                        for(int y = 0; y < mapHeight; y++){
                            bias = ((float)y/(float)mapHeight);
                            mountainNoise = (pN.Noise2D(x * mountainScale, y * mountainScale) + 1)/2;
                            trueMountainValue = mountainNoise * bias;
                            if(trueMountainValue > mountainThreshold && TerrArr[x,y] != TerrainType.Ocean){
                                TerrArr[x,y] = TerrainType.Mountain;
                            }
                        }
                    }
                    break;
            default: for(int x = 0; x < mapWidth; x++){
                        for(int y = 0; y < mapHeight; y++){
                            bias = ((float)x/(float)mapWidth);
                            mountainNoise = (pN.Noise2D(x * mountainScale, y * mountainScale) + 1)/2;
                            trueMountainValue = mountainNoise * bias;
                            if(trueMountainValue > mountainThreshold && TerrArr[x,y] != TerrainType.Ocean){
                                TerrArr[x,y] = TerrainType.Mountain;
                            }
                        }
                    }
                    break;
        }
    }
    private void GenerateRivers(System.Random rng, PerlinNoise pN, int OceanDir){
        //Getting map width and height
        int mapWidth = TerrArr.GetLength(0);
        int mapHeight = TerrArr.GetLength(1);
        //Declaring Variables
        float localRandom = -1;
        float localNoise = -1;
        //Adjustable Parameters
        float riverThreshold = 0.855f;
        float mountainScale = 0.08f;
        int deltaStartThreshold = 3;
        float deltaThreshold = 0.55f;
        int MaxRiverHeads = Mathf.FloorToInt((float)(mapWidth*mapHeight) * (1.0f/100.0f));
        int MaxInitialRiverHeads = Mathf.FloorToInt((float)MaxRiverHeads * (6.0f/10.0f));
        //Getting distances to oceans
        int[,] oceanDistances = GetDistancesFromTerrain(TerrainType.Ocean);
        //Looping and finding River Heads
        Queue<Vector2Int> RiverHeads = new Queue<Vector2Int>();
        for(int x = 0; x < mapWidth; x++){
            for(int y = 0; y < mapHeight; y++){
                localRandom = (float)rng.NextDouble();
                if(TerrArr[x,y] == TerrainType.Mountain && localRandom > riverThreshold && RiverHeads.Count < MaxInitialRiverHeads){
                    TerrArr[x,y] = TerrainType.Freshwater;
                    RiverHeads.Enqueue(new Vector2Int(x,y));
                }
            }
        }
        //Determining the directions
        Vector2Int GoodDir;
        Vector2Int OkayDir1;
        Vector2Int OkayDir2;
        Vector2Int BadDir;
        
        switch(OceanDir){
            case 0: GoodDir = Vector2Int.up;
                    OkayDir1 = Vector2Int.right;
                    OkayDir2 = Vector2Int.left;
                    BadDir = Vector2Int.down;
                    break;
            case 1: GoodDir = Vector2Int.right;
                    OkayDir1 = Vector2Int.up;
                    OkayDir2 = Vector2Int.down;
                    BadDir = Vector2Int.left;
                    break;
            case 2: GoodDir = Vector2Int.down;
                    OkayDir1 = Vector2Int.right;
                    OkayDir2 = Vector2Int.left;
                    BadDir = Vector2Int.up;
                    break;
            default: GoodDir = Vector2Int.left;
                    OkayDir1 = Vector2Int.up;
                    OkayDir2 = Vector2Int.down;
                    BadDir = Vector2Int.right;
                    break;
        }
        //Declaring to prevent redeclaration in river loop
        float randNum;
        int randChoice;
        //Setting up river loop
        Vector2Int[] DirectionArr = new Vector2Int[]{GoodDir,OkayDir1,OkayDir2,BadDir};
        List<Vector2Int> NextPointsList = new List<Vector2Int>();
        Vector2Int curPoint;
        Vector2Int nextPoint;
        TerrainType curTerrain;
        int riverLength;
        //Tracking River Completion
        List<Vector2Int> CoveredPoints = new List<Vector2Int>();
        //ThresholdArray
        float[] ThresholdArr;
        while(RiverHeads.Count > 0){
            //Clears the length covered so far and sets the length to 0
            CoveredPoints.Clear();
            riverLength = 0;
            //For each point, starts at the HeadPoint
            curPoint = RiverHeads.Dequeue();
            //Sets up the initial point
            if(GlobalHelpers.IsValidCoordinate(curPoint, mapWidth,mapHeight)){
                curTerrain = TerrArr[curPoint.x,curPoint.y];
                CoveredPoints.Add(curPoint);
            }else{
                continue;
            }
            while(curTerrain != TerrainType.Ocean && riverLength < mapWidth*2){
                //Loops over the river's points until they get to the sea
                if(GlobalHelpers.IsValidCoordinate(curPoint, mapWidth,mapHeight)){
                    //Finds the current terrain and a local noise value
                    curTerrain = TerrArr[curPoint.x,curPoint.y];
                    localNoise = (pN.Noise2D(curPoint.x*mountainScale,curPoint.y*mountainScale)+1)/2;
                    //Adds the point to the course of the river
                    CoveredPoints.Add(curPoint);
                    randNum = (float)rng.NextDouble();
                    //Merges with existing rivers, if they meet
                    if(curTerrain == TerrainType.Freshwater && riverLength != 0){
                        break;
                    }else{
                        //Sets the current point to freshwater
                        if(curTerrain != TerrainType.Ocean && curTerrain != TerrainType.Mountain){
                            TerrArr[curPoint.x,curPoint.y] = TerrainType.Freshwater;
                        }
                        //Clears the next points list
                        NextPointsList.Clear();
                        //Adds the next points, based on if the points are valid targets, i.e., inside the map and not a mountain
                        for(int i = 0; i < DirectionArr.Length; i++){
                            nextPoint = curPoint + DirectionArr[i];
                            if(!(CoveredPoints.Contains(nextPoint)) && GlobalHelpers.IsValidCoordinate(nextPoint,mapWidth,mapHeight) && TerrArr[nextPoint.x,nextPoint.y] != TerrainType.Mountain){
                                NextPointsList.Add(nextPoint);
                            }else{
                                continue;
                            }
                        }
                        //Threshold Array will be obtained based on the number of next points
                        ThresholdArr = GetThresholdSet(NextPointsList.Count);
                        if(ThresholdArr.Length == 0){
                            break;
                        }else{
                            //Chooses another point
                            randChoice = rng.Next(0, NextPointsList.Count);
                            nextPoint = NextPointsList[randChoice];
                            //Adds a chance to create a distributory/delta, depending on distance to the sea
                            if(oceanDistances[nextPoint.x,nextPoint.y] <= deltaStartThreshold){
                                if(randNum > deltaThreshold  && RiverHeads.Count < MaxRiverHeads){
                                    RiverHeads.Enqueue(nextPoint);
                                }
                            }            
                            for(int i = 0; i < ThresholdArr.Length; i++){
                                //Based on thresholds, the river goes in a new direction
                                if(localNoise < ThresholdArr[i]){
                                    curPoint = NextPointsList[i];
                                    break;
                                }
                            }
                        }                             
                        riverLength++;
                    }
                }else{
                    break;
                }
            }
        }
    }
    private void GenerateForests(System.Random rng){
        //Getting distances to rivers
        int[,] freshwaterDistances = GetDistancesFromTerrain(TerrainType.Freshwater);
        //Getting Map Dimensions
        int mapWidth = TerrArr.GetLength(0);
        int mapHeight = TerrArr.GetLength(1);
        //Declaration to prevent redclaration in loop
        int randNum;
        //Forest loop
        for(int x = 0; x < mapWidth; x++){
            for(int y = 0; y < mapHeight; y++){
                randNum = rng.Next(2,5);
                if(freshwaterDistances[x,y] < randNum && TerrArr[x,y] != TerrainType.Ocean && TerrArr[x,y] != TerrainType.Mountain && TerrArr[x,y] != TerrainType.Freshwater)
                {
                    TerrArr[x,y] = TerrainType.Forest;
                }
            }
        }
    }
    private void GenerateGrasslandAndDesert(System.Random rng){
        //Getting distances to rivers
        int[,] freshwaterDistances = GetDistancesFromTerrain(TerrainType.Freshwater);
        //Getting distances to oceans
        int[,] oceanDistances = GetDistancesFromTerrain(TerrainType.Ocean);

        //Getting Map Dimensions
        int mapWidth = TerrArr.GetLength(0);
        int mapHeight = TerrArr.GetLength(1);
        
        //Declaration to prevent redclaration in loop
        int randNum;

        //Grassland/Desert loop
        for(int x = 0; x < mapWidth; x++){
            for(int y = 0; y < mapHeight; y++){
                randNum = rng.Next(12,15);
                if(TerrArr[x,y] != TerrainType.Ocean && TerrArr[x,y] != TerrainType.Mountain && TerrArr[x,y] != TerrainType.Freshwater && TerrArr[x,y] != TerrainType.Forest){
                    if((freshwaterDistances[x,y] < randNum || oceanDistances[x,y] < randNum))
                    {
                        TerrArr[x,y] = TerrainType.Grassland;
                    }else{
                        TerrArr[x,y] = TerrainType.Desert;
                    }
                }                
            }
        }
    }
    private int[,] GetDistancesFromTerrain(TerrainType terrainType){
        //Getting Map Dimensions
        int mapWidth = TerrArr.GetLength(0);
        int mapHeight = TerrArr.GetLength(1);
        //Setting up distance arrays
        int[,] distances = new int[mapWidth,mapHeight];
        bool[,] visited = new bool[mapWidth,mapHeight];
        //Setting up queue
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        //Declaration to prevent redclaration in loop
        TerrainType terrain;
        //Preliminary set up
        for(int x = 0; x < mapWidth; x++){
            for(int y = 0; y < mapHeight; y++){
                terrain = TerrArr[x,y];
                if(terrain == terrainType){
                    distances[x,y] = 0;
                    visited[x,y] = true;
                    queue.Enqueue(new Vector2Int(x,y));
                }else{
                    distances[x,y] = int.MaxValue;
                }
            }
        }
        //
        Vector2Int[] directions = new Vector2Int[]{Vector2Int.up, Vector2Int.down,Vector2Int.left,Vector2Int.right};

        //Declaration to prevent redclaration in loop
        Vector2Int current;
        Vector2Int next;
        int curDist;
        int nextDist;

        //BFS implementation
        while(queue.Count > 0){
            current = queue.Dequeue();
            curDist = distances[current.x,current.y];
            nextDist = curDist + 1;
            foreach(Vector2Int dir in directions){
                next = current + dir;
                if(!(GlobalHelpers.IsValidCoordinate(next,mapWidth,mapHeight))){
                    continue;
                }
                if((visited[next.x,next.y])){
                    continue;
                }
                distances[next.x,next.y] = nextDist;
                visited[next.x,next.y] = true;
                queue.Enqueue(next);
            }
        }
        return distances;
    }
    private float[] GetThresholdSet(int choice){
        switch(choice){
            case 0: return new float[] {};
            case 1: return new float[] {1.0f};
            case 2: return new float[] {0.75f,1.0f};
            case 3: return new float[] {0.5f,0.75f,1.0f};
            default: return new float[] {0.5f, 0.745f, 0.95f, 1.0f};
        }
    }
}
