using System;
using System.IO;
using MGKit.Editor;
using NUnit.Framework;

public class WeChatTemplateBootstrapTests
{
    private string _tempRoot;

    [SetUp]
    public void SetUp()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "MGKit_WeChatTemplateTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    [TearDown]
    public void TearDown()
    {
        if (!string.IsNullOrEmpty(_tempRoot) && Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, true);
    }

    [Test]
    public void ResolveTemplateName_MatchesAllUnityAndTuanjieVersions()
    {
        Assert.AreEqual("WXTemplate", WeChatTemplateBootstrap.ResolveTemplateName(2019, 4, false));
        Assert.AreEqual("WXTemplate2020", WeChatTemplateBootstrap.ResolveTemplateName(2020, 1, false));
        Assert.AreEqual("WXTemplate2020", WeChatTemplateBootstrap.ResolveTemplateName(2021, 3, false));
        Assert.AreEqual("WXTemplate2020", WeChatTemplateBootstrap.ResolveTemplateName(2022, 2, false));
        Assert.AreEqual("WXTemplate2022", WeChatTemplateBootstrap.ResolveTemplateName(2022, 3, false));
        Assert.AreEqual("WXTemplate2022", WeChatTemplateBootstrap.ResolveTemplateName(6000, 0, false));
        Assert.AreEqual("WXTemplate2022TJ", WeChatTemplateBootstrap.ResolveTemplateName(2022, 3, true));
    }

    [Test]
    public void TryEnsureTemplate_SkipsCopyWhenTemplateAlreadyExists()
    {
        string destTemplateDir = Path.Combine(_tempRoot, "Assets", "WebGLTemplates", "WXTemplate2022");
        Directory.CreateDirectory(destTemplateDir);
        string existingIndex = Path.Combine(destTemplateDir, "index.html");
        File.WriteAllText(existingIndex, "existing-custom-html");

        string cacheTemplateDir = Path.Combine(
            _tempRoot, "Library", "PackageCache", "com.qq.weixin.minigame@abc123", "WebGLTemplates", "WXTemplate2022");
        Directory.CreateDirectory(cacheTemplateDir);
        File.WriteAllText(Path.Combine(cacheTemplateDir, "index.html"), "sdk-default-html");

        bool ok = WeChatTemplateBootstrap.TryEnsureTemplate(
            _tempRoot, out string templateName, out string sourceUsed, overrideTemplateName: "WXTemplate2022");

        Assert.IsTrue(ok);
        Assert.AreEqual("WXTemplate2022", templateName);
        Assert.AreEqual("already-present", sourceUsed);
        Assert.AreEqual("existing-custom-html", File.ReadAllText(existingIndex));
    }

    [Test]
    public void TryEnsureTemplate_CopiesFromPackageCacheAndSkipsMetaAndDsStore()
    {
        string cacheTemplateDir = Path.Combine(
            _tempRoot, "Library", "PackageCache", "com.qq.weixin.minigame@915d4bf4f6", "WebGLTemplates", "WXTemplate2022");
        string cacheDataDir = Path.Combine(cacheTemplateDir, "TemplateData");
        Directory.CreateDirectory(cacheDataDir);
        File.WriteAllText(Path.Combine(cacheTemplateDir, "index.html"), "<html/>");
        File.WriteAllText(Path.Combine(cacheTemplateDir, "index.html.meta"), "guid: aaa");
        File.WriteAllText(Path.Combine(cacheTemplateDir, ".DS_Store"), "mac");
        File.WriteAllText(Path.Combine(cacheDataDir, "style.css"), "body{}");
        File.WriteAllText(Path.Combine(cacheDataDir, "style.css.meta"), "guid: bbb");

        bool ok = WeChatTemplateBootstrap.TryEnsureTemplate(
            _tempRoot, out string templateName, out string sourceUsed, overrideTemplateName: "WXTemplate2022");

        Assert.IsTrue(ok);
        Assert.AreEqual("WXTemplate2022", templateName);
        Assert.AreEqual(Path.GetFullPath(cacheTemplateDir), sourceUsed);

        string destTemplateDir = Path.Combine(_tempRoot, "Assets", "WebGLTemplates", "WXTemplate2022");
        Assert.IsTrue(File.Exists(Path.Combine(destTemplateDir, "index.html")));
        Assert.IsTrue(File.Exists(Path.Combine(destTemplateDir, "TemplateData", "style.css")));
        Assert.IsFalse(File.Exists(Path.Combine(destTemplateDir, "index.html.meta")));
        Assert.IsFalse(File.Exists(Path.Combine(destTemplateDir, ".DS_Store")));
        Assert.IsFalse(File.Exists(Path.Combine(destTemplateDir, "TemplateData", "style.css.meta")));
    }

    [Test]
    public void TryEnsureTemplate_RepairsEmptyDestinationDirFromEmbeddedPackage()
    {
        string emptyDestDir = Path.Combine(_tempRoot, "Assets", "WebGLTemplates", "WXTemplate2022");
        Directory.CreateDirectory(emptyDestDir);

        string embeddedTemplateDir = Path.Combine(
            _tempRoot, "Packages", "com.qq.weixin.minigame", "WebGLTemplates", "WXTemplate2022");
        Directory.CreateDirectory(embeddedTemplateDir);
        File.WriteAllText(Path.Combine(embeddedTemplateDir, "index.html"), "embedded-html");

        bool ok = WeChatTemplateBootstrap.TryEnsureTemplate(
            _tempRoot, out _, out string sourceUsed, overrideTemplateName: "WXTemplate2022");

        Assert.IsTrue(ok);
        Assert.AreEqual(Path.GetFullPath(embeddedTemplateDir), sourceUsed);
        Assert.AreEqual("embedded-html", File.ReadAllText(Path.Combine(emptyDestDir, "index.html")));
    }

    [Test]
    public void TryEnsureTemplate_ReturnsFalseWhenNoSdkSourceExists()
    {
        bool ok = WeChatTemplateBootstrap.TryEnsureTemplate(
            _tempRoot, out string templateName, out string sourceUsed, overrideTemplateName: "WXTemplate2022");

        Assert.IsFalse(ok);
        Assert.AreEqual("WXTemplate2022", templateName);
        Assert.IsNull(sourceUsed);
        Assert.IsFalse(Directory.Exists(Path.Combine(_tempRoot, "Assets", "WebGLTemplates", "WXTemplate2022")));
    }
}
