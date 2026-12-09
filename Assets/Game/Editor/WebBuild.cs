// =============================================================
//  메뉴 [04:04 > 웹 빌드] 한 번으로 WebGL 빌드
//  - 결과는 프로젝트 폴더 옆의 docs 폴더 (예: F:\ROOM404_Build\docs)
//  - 압축은 Brotli + Decompression Fallback (Cloudflare / GitHub Pages 에서 그대로 열림)
//  - 이 docs 폴더를 저장소의 docs 에 넣고 푸시하면 workers.dev 가 자동으로 바뀜
// =============================================================
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebBuild
{
    [MenuItem("04:04/웹 빌드 (프로젝트 옆 docs 폴더)", priority = 50)]
    public static void Build()
    {
        string projectDir = Directory.GetParent(Application.dataPath).FullName;
        string outDir = Path.Combine(Directory.GetParent(projectDir).FullName, "docs");

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        var s = report.summary;
        if (s.result == BuildResult.Succeeded)
            Debug.Log($"[웹 빌드] 성공 → {outDir}  ({s.totalSize / (1024f * 1024f):F1} MB, {s.totalTime.TotalSeconds:F0}초)");
        else
            Debug.LogError($"[웹 빌드] 실패 ({s.result}). 오류 {s.totalErrors}개 → Console 확인");
    }
}
