# Overview

1. Tensor field editor
2. Road generation
3. Building/Park generation
4. 3D visualization

# Roadmap

| Week | What to do |
|------|------------|
| 1 (4/7~4/12) | Tensor field editor <br> Road Generation |
| 2 (4/13~4/19) | Road Visualization <br> Building/Park generation |
| 3 (4/20~4/26) | 3D visualization |
| 4 (4/27~4/30) | buffer week |

# Technical Framework

## Tensor Field Editor
All wrapped in a tensor field class

__Sampling method__: world space coord to get a value

__Boundary__: A field representing boundary (sdf or something)

__Chunk__: any kind of shapes implmenting the sampling interface (returns a value at a given world space)
- Get Starting Points: get points to start generating road from


## Road Generation

Generate road graph with different width

__Raw Structure__: segments

turn into

__Graph__: adjacency list graph
- edge: should have width (representing road type)

### Procedure
Generate the widest road structure -> calculate blocks -> generate road inside blocks -> back to the beginning (recursively)

This is how there are random detail levels of the roads

## Building Generation

- given a road structure, gets all the blocks
- for each block, generate buildings