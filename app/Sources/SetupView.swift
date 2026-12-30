// Multisim 14.2 for Mac
// Copyright (C) 2026  the Multisim 14.2 for Mac contributors
// GNU General Public License, version 3 or later. See the LICENSE file.

import SwiftUI

struct SetupView: View {
    @ObservedObject var setup: Setup
    let openMultisim: () -> Void
    let requestStop: () -> Void
    let requestCompilers: () -> Void
    let requestUninstall: () -> Void

    static let size = CGSize(width: 620, height: 580)

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            if setup.page == .home {
                home
            } else {
                header
                content
                    .tint(.brand)
                    .padding(28)
                    .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
                Divider()
                buttons
                    .padding(.horizontal, 28)
                    .padding(.vertical, 16)
            }
        }
        .frame(width: Self.size.width, height: Self.size.height)
        .ignoresSafeArea()
    }

    private var header: some View {
        HStack(spacing: 16) {
            icon(64)
            VStack(alignment: .leading, spacing: 2) {
                Text(Texts.name).font(.title.bold())
                Text(Texts.subtitle).opacity(0.85)
            }
        }
        .foregroundStyle(.white)
        .padding(.horizontal, 28)
        .padding(.top, 38)
        .padding(.bottom, 20)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Backdrop(isNarrow: true))
    }

    private func icon(_ size: CGFloat) -> some View {
        Image(nsImage: NSApp.applicationIconImage)
            .resizable()
            .frame(width: size, height: size)
            .shadow(color: .black.opacity(0.3), radius: size / 10, y: size / 20)
            .accessibilityHidden(true)
    }

    // MARK: The start window

    private var home: some View {
        VStack(spacing: 0) {
            VStack(spacing: 0) {
                icon(100)
                Text(Texts.name).font(.system(size: 32, weight: .bold)).padding(.top, 8)
                Text(subtitle).font(.title3).opacity(0.85).padding(.top, 2)
                Group {
                    if setup.multisim == .starting { starting } else { openButton }
                }
                .frame(height: 64)
                .padding(.top, 14)
            }
            .foregroundStyle(.white)
            .frame(maxWidth: .infinity)
            .frame(height: 300)
            .background(Backdrop())
            VStack(spacing: 14) {
                actions
                HStack(alignment: .firstTextBaseline, spacing: 10) {
                    Image(systemName: "lightbulb").foregroundStyle(.tint).accessibilityHidden(true)
                    Text(Texts.tip).fixedSize(horizontal: false, vertical: true)
                }
                .font(.callout)
                .foregroundStyle(.secondary)
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(.horizontal, 14)
                Spacer(minLength: 0)
                Text(Texts.unofficial).font(.caption).foregroundStyle(.secondary)
            }
            .tint(.brand)
            .padding(.horizontal, 28)
            .padding(.top, 20)
            .padding(.bottom, 14)
        }
    }

    private var subtitle: String {
        switch setup.multisim {
        case .closed: Texts.homeSubtitle
        case .starting: Texts.starting
        case .open: Texts.isOpen
        }
    }

    private var openButton: some View {
        Button(setup.multisim == .open ? Texts.show : Texts.open, action: openMultisim)
            .buttonStyle(MainButton(isLarge: true))
            .keyboardShortcut(.defaultAction)
    }

    private var starting: some View {
        VStack(spacing: 10) {
            ProgressView().progressViewStyle(.linear).frame(width: 260).tint(.wave)
            Text(Texts.startingHint).font(.callout).opacity(0.85)
        }
        .environment(\.colorScheme, .dark)
    }

    private var actions: some View {
        VStack(spacing: 0) {
            ActionRow(symbol: "doc.text", title: Texts.createReport, text: Texts.reportHint) { Report.create() }
            Divider().padding(.leading, 54)
            if !Multisim.hasCompilers {
                ActionRow(symbol: "chevron.left.forwardslash.chevron.right", title: Texts.addCompilers, text: Texts.addCompilersText, action: requestCompilers)
                    .disabled(setup.multisim == .starting)
                Divider().padding(.leading, 54)
            }
            ActionRow(symbol: "trash", title: Texts.uninstall, text: Texts.uninstallHint, color: .red, action: requestUninstall)
                .disabled(setup.multisim == .starting)
        }
        .background(.quaternary.opacity(0.5))
        .clipShape(RoundedRectangle(cornerRadius: 12))
    }

    // MARK: Setup

    @ViewBuilder private var content: some View {
        switch setup.page {
        case .welcome: welcome
        case .working: working
        case .failed(let code): message("exclamationmark.triangle.fill", .orange, Texts.problem, Texts.explanation(code))
        case .ready: ready
        case .home: EmptyView() // see above
        case .uninstalling:
            VStack(alignment: .leading, spacing: 16) {
                Text(Texts.uninstalling).font(.title2.bold())
                ProgressView().progressViewStyle(.linear)
            }
        case .removed: message("checkmark.circle.fill", .green, Texts.removed, setup.appIsInTrash ? Texts.removedText : Texts.removedByHandText)
        }
    }

    private var welcome: some View {
        VStack(alignment: .leading, spacing: 18) {
            Text(setup.isRepair ? Texts.repair : Texts.welcome).font(.title3)
            VStack(alignment: .leading, spacing: 10) {
                ForEach(setup.isRepair ? Texts.repairFacts : Texts.facts, id: \.text) { row($0.symbol, $0.text) }
            }
            Spacer(minLength: 0)
            if !setup.isRepair { Toggle(Texts.compilers, isOn: $setup.withCompilers) }
            if !setup.isRepair || setup.needsRosetta {
                VStack(alignment: .leading, spacing: 6) {
                    Toggle(Texts.accept, isOn: $setup.accepted)
                    HStack(spacing: 14) {
                        if !setup.isRepair {
                            Link("NI Multisim", destination: URL(string: "https://www.ni.com/en/about-ni/legal/software-license-agreement.html")!)
                            Link("Microsoft .NET", destination: URL(string: "https://dotnet.microsoft.com/en-us/dotnet_library_license.htm")!)
                        }
                        if setup.needsRosetta { Link("Apple Rosetta", destination: URL(string: "https://www.apple.com/legal/sla/")!) }
                        if !setup.isRepair, setup.withCompilers { Text(Texts.acceptHiTech).foregroundStyle(.secondary) }
                    }
                    .padding(.leading, 20)
                }
            }
        }
    }

    private var working: some View {
        VStack(alignment: .leading, spacing: 22) {
            VStack(alignment: .leading, spacing: 10) {
                Text(Texts.stage(setup.stage)).font(.title2.bold())
                if let fraction = setup.fraction {
                    ProgressView(value: fraction)
                } else {
                    ProgressView().progressViewStyle(.linear)
                }
                Text(setup.detail.isEmpty ? " " : setup.detail)
                    .foregroundStyle(.secondary)
                    .monospacedDigit()
            }
            VStack(alignment: .leading, spacing: 9) {
                ForEach(stages, id: \.self) { stage in
                    let state = position(of: stage)
                    HStack(spacing: 10) {
                        Image(systemName: state < 0 ? "checkmark.circle.fill" : state == 0 ? "arrow.right.circle.fill" : "circle")
                            .foregroundStyle(state < 0 ? AnyShapeStyle(.green) : state == 0 ? AnyShapeStyle(.tint) : AnyShapeStyle(.tertiary))
                            .accessibilityHidden(true)
                        Text(Texts.stage(stage)).foregroundStyle(state > 0 ? .secondary : .primary)
                    }
                }
            }
        }
    }

    private var stages: [Stage] {
        if setup.isRepair { return [.check, .download, .wine] }
        return Stage.allCases.filter { $0 != .compilers || setup.withCompilers }
    }

    /// Below zero: done. Zero: now. Above zero: still to come.
    private func position(of stage: Stage) -> Int {
        let all = Stage.allCases
        return all.firstIndex(of: stage)! - all.firstIndex(of: setup.stage)!
    }

    private var ready: some View {
        VStack(alignment: .leading, spacing: 20) {
            Label { Text(Texts.ready) } icon: { Image(systemName: "checkmark.circle.fill").foregroundStyle(.green) }
                .font(.title2.bold())
            VStack(alignment: .leading, spacing: 14) {
                if setup.compilersFailed { row("exclamationmark.triangle", Texts.compilersFailed) }
                ForEach(Texts.firstSteps, id: \.text) { row($0.symbol, $0.text) }
            }
        }
    }

    private func message(_ symbol: String, _ color: Color, _ title: String, _ text: String) -> some View {
        VStack(alignment: .leading, spacing: 14) {
            Label { Text(title) } icon: { Image(systemName: symbol).foregroundStyle(color) }
                .font(.title2.bold())
            Text(text).fixedSize(horizontal: false, vertical: true).textSelection(.enabled)
        }
    }

    private func row(_ symbol: String, _ text: String) -> some View {
        HStack(alignment: .firstTextBaseline, spacing: 12) {
            Image(systemName: symbol)
                .foregroundStyle(.tint)
                .frame(width: 22)
                .accessibilityHidden(true)
            Text(text).fixedSize(horizontal: false, vertical: true)
        }
    }

    @ViewBuilder private var buttons: some View {
        HStack {
            switch setup.page {
            case .welcome:
                // Only after an attempt that was stopped or went wrong.
                if FileManager.default.fileExists(atPath: Multisim.log.path) {
                    Button(Texts.createReport) { Report.create() }
                }
                if Multisim.hasFiles { Button(Texts.uninstall, action: requestUninstall) }
                Spacer()
                Button(Texts.quit) { NSApp.terminate(nil) }
                Button(Texts.install) { setup.install() }
                    .buttonStyle(MainButton()).keyboardShortcut(.defaultAction)
                    .disabled(!setup.accepted && (!setup.isRepair || setup.needsRosetta))
            case .working:
                Spacer()
                Button(Texts.cancel, action: requestStop).keyboardShortcut(.cancelAction)
            case .failed(let code):
                Button(Texts.createReport) { Report.create() }
                Spacer()
                Button(Texts.quit) { NSApp.terminate(nil) }
                if code == "compilers" {
                    Button(Texts.tryAgain) { setup.installCompilers() }.buttonStyle(MainButton()).keyboardShortcut(.defaultAction)
                } else if code == "remove" {
                    Button(Texts.tryAgain) { setup.uninstall() }.buttonStyle(MainButton()).keyboardShortcut(.defaultAction)
                } else if code != "chip" && code != "macos" {
                    Button(Texts.tryAgain) { setup.install() }.buttonStyle(MainButton()).keyboardShortcut(.defaultAction)
                }
            case .ready:
                Spacer()
                Button(Texts.open, action: openMultisim).buttonStyle(MainButton()).keyboardShortcut(.defaultAction)
            case .home, .uninstalling:
                EmptyView()
            case .removed:
                Spacer()
                Button(Texts.quit) { NSApp.terminate(nil) }.buttonStyle(MainButton()).keyboardShortcut(.defaultAction)
            }
        }
        .controlSize(.large)
        .frame(minHeight: 28)
    }
}

// MARK: The looks, in the colours of the icon

extension Color {
    static let brand = Color(nsColor: NSColor(name: nil) { appearance in
        appearance.bestMatch(from: [.aqua, .darkAqua]) == .darkAqua
            ? NSColor(srgbRed: 0x4F / 255, green: 0xB8 / 255, blue: 0xB5 / 255, alpha: 1)
            : NSColor(srgbRed: 0x1C / 255, green: 0x78 / 255, blue: 0x7C / 255, alpha: 1)
    })
    static let wave = Color(red: 1, green: 0xC9 / 255, blue: 0x4D / 255)
}

/// The one button that people are meant to click.
struct MainButton: ButtonStyle {
    var isLarge = false
    @Environment(\.isEnabled) private var isEnabled

    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .font(isLarge ? .title3.weight(.semibold) : .body.weight(.semibold))
            .foregroundStyle(Color(red: 0x11 / 255, green: 0x22 / 255, blue: 0x30 / 255))
            .padding(.horizontal, isLarge ? 34 : 16)
            .padding(.vertical, isLarge ? 12 : 6)
            .background(Color.wave, in: Capsule())
            .brightness(configuration.isPressed ? -0.12 : 0)
            .opacity(isEnabled ? 1 : 0.4)
            .contentShape(Capsule())
    }
}

/// One line of the list in the start window.
struct ActionRow: View {
    let symbol: String
    let title: String
    let text: String
    var color = Color.brand
    let action: () -> Void
    /// Written out, because Apple's Command Line Tools cannot build @State.
    private let isHovered = State(initialValue: false)
    @Environment(\.isEnabled) private var isEnabled

    var body: some View {
        Button(action: action) {
            HStack(spacing: 14) {
                Image(systemName: symbol)
                    .foregroundStyle(color)
                    .frame(width: 26)
                    .accessibilityHidden(true)
                VStack(alignment: .leading, spacing: 1) {
                    Text(title).fontWeight(.medium)
                    Text(text).font(.callout).foregroundStyle(.secondary)
                }
                Spacer(minLength: 0)
                Image(systemName: "chevron.right")
                    .font(.caption.weight(.semibold))
                    .foregroundStyle(.tertiary)
                    .accessibilityHidden(true)
            }
            .padding(.horizontal, 14)
            .padding(.vertical, 9)
            .background(.primary.opacity(isHovered.wrappedValue && isEnabled ? 0.06 : 0))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .opacity(isEnabled ? 1 : 0.4)
        .onHover { isHovered.wrappedValue = $0 }
    }
}

/// The colours of the icon with the traces of a circuit board.
struct Backdrop: View {
    /// Then there are none on the left, where the icon is.
    var isNarrow = false
    /// Each one: where it starts, and how far it goes across, diagonally and across again.
    private static let traces: [(x: CGFloat, y: CGFloat, across: CGFloat, down: CGFloat, on: CGFloat)] = [
        (0, 0.30, 0.10, 0.14, 0.05), (0, 0.44, 0.07, 0.14, 0.09), (0, 0.58, 0.04, 0.14, 0.05), (0, 0.86, 0.12, -0.10, 0.06),
        (1, 0.20, -0.08, 0.14, -0.06), (1, 0.34, -0.05, 0.14, -0.10), (1, 0.62, -0.10, -0.08, -0.03), (1, 0.80, -0.06, 0.08, -0.10),
    ]

    var body: some View {
        LinearGradient(
            colors: [
                Color(red: 0x2B / 255, green: 0x8F / 255, blue: 0x8E / 255),
                Color(red: 0x1B / 255, green: 0x5F / 255, blue: 0x7A / 255),
                Color(red: 0x15 / 255, green: 0x3E / 255, blue: 0x63 / 255),
            ], startPoint: .topLeading, endPoint: .bottomTrailing)
            .overlay {
                Canvas { context, size in
                    for trace in Self.traces where trace.x > 0 || !isNarrow {
                        let height = trace.down * size.height
                        var point = CGPoint(x: trace.x * size.width, y: trace.y * size.height)
                        var path = Path()
                        path.move(to: point)
                        point.x += trace.across * size.width
                        path.addLine(to: point)
                        point.x += trace.across < 0 ? -abs(height) : abs(height)
                        point.y += height
                        path.addLine(to: point)
                        point.x += trace.on * size.width
                        path.addLine(to: point)
                        path.addEllipse(in: CGRect(x: point.x - 4, y: point.y - 4, width: 8, height: 8))
                        context.stroke(path, with: .color(.white.opacity(0.14)), lineWidth: 2)
                    }
                }
            }
            .accessibilityHidden(true)
    }
}
