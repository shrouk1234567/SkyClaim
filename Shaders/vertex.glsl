#version 330 core
layout (location = 0) in vec2 aPosition;
layout (location = 1) in vec4 aColor;

uniform mat3 uProjection;   // virtual pixels -> clip space (includes camera shake)
uniform mat3 uModel;        // translate / rotate / scale / shear / reflect
uniform float uPointSize;

out vec4 vColor;

void main()
{
    vec3 position = uProjection * uModel * vec3(aPosition, 1.0);
    gl_Position = vec4(position.xy, 0.0, 1.0);
    gl_PointSize = uPointSize;
    vColor = aColor;
}
