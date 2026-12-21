using CK.Core;
using NUnit.Framework;
using Shouldly;
using System;
using System.Xml.Linq;

namespace CK.CodeGen.Tests;

[TestFixture]
public class DocumentationTextBuilderTests
{
    static string Markdown( string xml, Action<DocumentationTextBuilder>? configure = null )
    {
        var b = new DocumentationTextBuilder();
        configure?.Invoke( b );
        b.AppendSummaryAndRemarks( new[] { XElement.Parse( $"<member>{xml}</member>", LoadOptions.PreserveWhitespace ) } );
        return b.ToString().ReplaceLineEndings( "\n" );
    }

    [Test]
    public void summary_and_remarks_become_markdown()
    {
        Markdown( """
            <summary>
            The <c>Name</c> of a <see cref="T:CK.Core.IResourceGroup"/>, see <see cref="M:CK.Core.Foo.Bar(System.Int32)"/>
            and <see cref="M:CK.Core.Foo.#ctor"/> (<paramref name="x"/>, <see langword="null"/>).
            <para>
            A second paragraph.
            </para>
            </summary>
            <remarks>Some remarks.</remarks>
            <param name="x">Ignored.</param>
            """ ).ShouldBe( """
            The `Name` of a IResourceGroup, see Foo.Bar
            and Foo (x, `null`).

            A second paragraph.

            Some remarks.
            """.ReplaceLineEndings( "\n" ) );
    }

    [Test]
    public void inline_elements_stay_in_their_line()
    {
        Markdown( """
            <summary>Uses <b>the</b> remote, <i>if</i> <em>any</em>, <strong>this</strong>, <u>that</u> and
            <a href="https://example.com">the site</a>.</summary>
            """ ).ShouldBe( """
            Uses **the** remote, *if* *any*, **this**, that and
            [the site](https://example.com).
            """.ReplaceLineEndings( "\n" ) );
    }

    [Test]
    public void an_element_after_a_block_starts_a_new_line()
    {
        Markdown( """<summary><para>A.</para><see cref="T:X.Y"/> starts a paragraph, <c>c</c> too.</summary>""" )
            .ShouldBe( "A.\n\nY starts a paragraph, `c` too." );
    }

    [Test]
    public void a_last_paragraph_or_list_ends_with_its_element()
    {
        // The empty line that ends a <para> or a <list> separates it from what follows in its element only: the next
        // line that the caller appends (a "@returns" in a TypeScript comment) follows it.
        var b = new DocumentationTextBuilder();
        b.AppendLinesFromXElement( XElement.Parse( "<param>The string.\n<para>Just like in summary.</para>\n</param>", LoadOptions.PreserveWhitespace ) )
         .AppendLine( "@returns The value.", true );
        b.ToString().ReplaceLineEndings( "\n" ).ShouldBe( "The string.\n\nJust like in summary.\n@returns The value." );
        b.Reset()
         .AppendLinesFromXElement( XElement.Parse( "<param>Two:\n<list type=\"bullet\"><item>a</item><item>b</item></list>\n</param>", LoadOptions.PreserveWhitespace ) )
         .AppendLine( "@returns The value.", true );
        b.ToString().ReplaceLineEndings( "\n" ).ShouldBe( "Two:\n- a\n- b\n@returns The value." );
    }

    [Test]
    public void lists_become_markdown_lists()
    {
        // The documentation of CK.AppIdentity.AuthCenter.Remote's RemoteAuthCenterFeatureDriver (shortened).
        Markdown( """
            <summary>
            The Remote side of the "AuthCenter" asymmetric feature (see <see cref="T:A.AuthCenterFeature"/>): a local party that doesn't
            allow "AuthCenter" (in its "Local") uses <b>the</b> remote that allows "AuthCenterRemote", if any.
            <para>
            The model of the link (<see cref="T:A.AuthCenterRemoteConfiguration"/>) selects the mode in which the Authentication Center
            is used:
            <list type="bullet">
              <item>by default, on its channel: the local party gets a <see cref="T:A.CrisAuthCenter"/> (shared with this remote) and a
              <see cref="T:A.RemoteAuthCenter"/> (the Authentication Center is asked about the session of every proof);</item>
              <item>
              <c>"AuthCenterRemote": { "Anchored": true }</c>: the Authentication Center must have a trust anchor, the local party
              gets a <see cref="T:A.CrisAuthCenter"/> and an <see cref="T:A.AnchoredAuthCenter"/>.
              </item>
            </list>
            </para>
            </summary>
            """ ).ShouldBe( """
            The Remote side of the "AuthCenter" asymmetric feature (see AuthCenterFeature): a local party that doesn't
            allow "AuthCenter" (in its "Local") uses **the** remote that allows "AuthCenterRemote", if any.

            The model of the link (AuthCenterRemoteConfiguration) selects the mode in which the Authentication Center
            is used:
            - by default, on its channel: the local party gets a CrisAuthCenter (shared with this remote) and a
              RemoteAuthCenter (the Authentication Center is asked about the session of every proof);
            - `"AuthCenterRemote": { "Anchored": true }`: the Authentication Center must have a trust anchor, the local party
              gets a CrisAuthCenter and an AnchoredAuthCenter.
            """.ReplaceLineEndings( "\n" ) );
    }

    [Test]
    public void numbered_lists_terms_and_nested_lists()
    {
        Markdown( """
            <summary>
            Steps:
            <list type="number">
              <item><term>Dropped objects</term><description>An object is lost.</description></item>
              <item>
              <term><c>Run()</c></term>
              <description>
              runs it.
              <para>Then it stops.</para>
              </description>
              </item>
              <item>Nested:
              <list type="bullet"><item>a</item><item>b</item></list>
              </item>
            </list>
            After the list.
            </summary>
            """ ).ShouldBe( """
            Steps:
            1. **Dropped objects**: An object is lost.
            2. **`Run()`**: runs it.

               Then it stops.
            3. Nested:
               - a
               - b

            After the list.
            """.ReplaceLineEndings( "\n" ) );
    }

    [Test]
    public void list_items_are_indented_after_the_line_prefix()
    {
        var b = new DocumentationTextBuilder( "/**", " * " );
        b.AppendLinesFromXElement( XElement.Parse( """
            <summary>
            Two:
            <list type="bullet">
            <item>first one
            on two lines;</item>
            <item>second.</item>
            </list>
            </summary>
            """, LoadOptions.PreserveWhitespace ) );
        b.ToString().ReplaceLineEndings( "\n" ).ShouldBe( "/**\n * Two:\n * - first one\n *   on two lines;\n * - second." );
    }

    [Test]
    public void the_text_of_a_reference_wins_and_a_handler_can_format_it()
    {
        Markdown( """<summary>See <see cref="T:A.B.C">the C type</see>.</summary>""" ).ShouldBe( "See the C type." );
        var md = new DocumentationTextBuilder()
                    .AppendLinesFromXElement( XElement.Parse( """<summary>See <see cref="P:A.B.C.Name"/>.</summary>""" ),
                                              ( kind, type, member, text ) => $"[{kind}|{type}|{member}]" )
                    .ToString();
        md.ShouldBe( "See [P|A.B.C|Name]." );
    }

    [Test]
    public void unsupported_references_are_kept_or_throw()
    {
        Markdown( """<summary>In <see cref="N:CK.Core"/>.</summary>""" ).ShouldBe( "In CK.Core." );
        Markdown( """<summary>In <see cref="!Unknown"/>.</summary>""" ).ShouldBe( "In ~~!Unknown~~." );
        Should.Throw<CKException>( () => Markdown( """<summary>In <see cref="N:CK.Core"/>.</summary>""", b => b.ThrowOnUnsupportedCodeRef = true ) );
    }

    [Test]
    public void the_gets_or_sets_prefix_can_be_removed()
    {
        var b = new DocumentationTextBuilder();
        using( b.RemoveGetOrSetPrefix() )
        {
            b.AppendSummaryAndRemarks( new[] { XElement.Parse( "<member><summary>Gets or sets the name.</summary></member>" ) } );
        }
        b.ToString().ShouldBe( "The name." );
        b.Reset().AppendSummaryAndRemarks( new[] { XElement.Parse( "<member><summary>Gets the name.</summary></member>" ) } );
        b.ToString().ShouldBe( "Gets the name." );
    }

    [Test]
    public void a_header_and_a_line_prefix()
    {
        var b = new DocumentationTextBuilder( "/**", " * " );
        b.IsEmpty.ShouldBeTrue();
        b.ToString().ShouldBeEmpty();
        b.AppendText( "A", true, true, true, false ).AppendEmptyLine().AppendText( "B", true, true, true, false );
        b.ToString().ReplaceLineEndings( "\n" ).ShouldBe( "/**\n * A\n * \n * B" );
    }
}
