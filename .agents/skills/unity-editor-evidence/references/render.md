# Render settings

Read m_CustomRenderPipeline in ProjectSettings/GraphicsSettings.asset and customRenderPipeline for each relevant quality level in ProjectSettings/QualitySettings.asset. An explicit quality asset takes precedence for that level; a null override falls back to Graphics. If both are null, metadata indicates Built-in for that level. Do not infer URP/HDRP from Shader Graph or pipeline core packages. Distinguish serialized configuration from the actual active Editor or player; an unresolved non-null reference needs a matching asset identity, not a guess.
